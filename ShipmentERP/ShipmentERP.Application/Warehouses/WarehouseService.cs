using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Warehouses;

public record CreateInventoryItemRequest(int WarehouseId, string Sku, string Name, string Category, int QuantityOnHand, int ReorderLevel, decimal UnitValue);
public record RecordInventoryMovementRequest(int InventoryItemId, InventoryMovementType MovementType, int Quantity, int? ShipmentId, string ReferenceNumber, string Notes);

public class WarehouseService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly AuditAndNotificationService _audit;

    public WarehouseService(IApplicationDbContext db, ICurrentUserService currentUser, AuditAndNotificationService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<object> GetWarehousesAsync(CancellationToken ct = default) =>
        await _db.Warehouses.Select(w => new
        {
            w.Id,
            w.Code,
            w.Name,
            w.City,
            w.Address,
            w.CapacityUnits,
            w.UsedUnits,
            UtilizationPercent = w.CapacityUnits > 0 ? Math.Round((decimal)w.UsedUnits / w.CapacityUnits * 100m, 1) : 0m
        }).ToListAsync(ct);

    public async Task<object> GetInventoryItemsAsync(CancellationToken ct = default) =>
        await _db.InventoryItems.Include(i => i.Warehouse)
            .Select(i => new
            {
                i.Id,
                i.Sku,
                i.Name,
                i.Category,
                WarehouseCode = i.Warehouse.Code,
                WarehouseName = i.Warehouse.Name,
                i.WarehouseId,
                i.QuantityOnHand,
                i.ReservedQuantity,
                AvailableQuantity = i.QuantityOnHand - i.ReservedQuantity,
                i.ReorderLevel,
                i.UnitValue,
                IsLowStock = (i.QuantityOnHand - i.ReservedQuantity) <= i.ReorderLevel
            }).ToListAsync(ct);

    public async Task<InventoryItem> CreateInventoryItemAsync(CreateInventoryItemRequest req, CancellationToken ct = default)
    {
        if (req.QuantityOnHand < 0 || req.ReorderLevel < 0 || req.UnitValue < 0)
            throw new DomainException("Quantity, reorder level, and unit value cannot be negative.", "INVALID_INVENTORY_VALUES");

        var item = new InventoryItem
        {
            WarehouseId = req.WarehouseId,
            Sku = req.Sku,
            Name = req.Name,
            Category = req.Category,
            QuantityOnHand = req.QuantityOnHand,
            ReorderLevel = req.ReorderLevel,
            UnitValue = req.UnitValue,
            CreatedBy = _currentUser.Username
        };
        _db.InventoryItems.Add(item);
        _audit.AddAudit("CreateInventoryItem", "InventoryItem", req.Sku, $"Added {req.Name} (Qty: {req.QuantityOnHand})");
        await _db.SaveChangesAsync(ct);
        return item;
    }

    public async Task<InventoryMovement> RecordMovementAsync(RecordInventoryMovementRequest req, CancellationToken ct = default)
    {
        if (req.Quantity <= 0)
            throw new DomainException("Movement quantity must be greater than zero.", "INVALID_QUANTITY");

        var item = await _db.InventoryItems.FindAsync([req.InventoryItemId], ct)
            ?? throw new DomainException("Inventory item not found.", "NOT_FOUND");

        if (req.MovementType is InventoryMovementType.Outbound or InventoryMovementType.Damaged)
        {
            if (item.AvailableQuantity < req.Quantity)
                throw new DomainException($"Insufficient available stock for {item.Sku}.", "INSUFFICIENT_STOCK");
            item.QuantityOnHand -= req.Quantity;
        }
        else if (req.MovementType == InventoryMovementType.Inbound)
        {
            item.QuantityOnHand += req.Quantity;
        }

        var movement = new InventoryMovement
        {
            InventoryItemId = item.Id,
            WarehouseId = item.WarehouseId,
            ShipmentId = req.ShipmentId,
            MovementType = req.MovementType,
            Quantity = req.Quantity,
            ReferenceNumber = req.ReferenceNumber,
            Notes = req.Notes,
            CreatedBy = _currentUser.Username
        };

        _db.InventoryMovements.Add(movement);
        _audit.AddAudit("InventoryMovement", "InventoryItem", item.Sku, $"{req.MovementType} Qty={req.Quantity} Ref={req.ReferenceNumber}");
        await _db.SaveChangesAsync(ct);
        return movement;
    }

    public async Task<object> GetMovementsAsync(CancellationToken ct = default) =>
        await _db.InventoryMovements.Include(m => m.InventoryItem).Include(m => m.Warehouse)
            .OrderByDescending(m => m.MovementDate)
            .Take(100)
            .Select(m => new
            {
                m.Id,
                Sku = m.InventoryItem.Sku,
                ItemName = m.InventoryItem.Name,
                Warehouse = m.Warehouse.Code,
                MovementType = m.MovementType.ToString(),
                m.Quantity,
                m.ReferenceNumber,
                m.Notes,
                m.MovementDate
            }).ToListAsync(ct);
}
