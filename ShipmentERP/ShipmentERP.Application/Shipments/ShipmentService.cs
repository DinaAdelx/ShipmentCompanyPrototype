using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Shipments;

public record CreateShipmentFromOrderRequest(int SalesOrderId, int WarehouseId, bool RequiresExternalCarrier, DateTime? ScheduledPickupDate, DateTime? EstimatedDeliveryDate);
public record AssignShipmentRequest(int? DriverId, int? VendorId, string? ExternalCarrierCode, string AssignmentNotes);
public record DispatchShipmentRequest(int? InventoryItemId, int QuantityUsed, string Location, string Notes);
public record UpdateShipmentStatusRequest(ShipmentStatus NextStatus, string Location, string Notes);

public class ShipmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly AuditAndNotificationService _audit;
    private readonly IEnumerable<ICarrierApiAdapter> _carrierAdapters;

    public ShipmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        AuditAndNotificationService audit,
        IEnumerable<ICarrierApiAdapter> carrierAdapters)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _carrierAdapters = carrierAdapters;
    }

    public async Task<object> GetShipmentsAsync(string? status = null, CancellationToken ct = default)
    {
        var query = _db.Shipments
            .Include(s => s.Customer)
            .Include(s => s.Warehouse)
            .Include(s => s.TrackingHistory)
            .Include(s => s.Assignments).ThenInclude(a => a.Driver).ThenInclude(d => d!.Employee)
            .Include(s => s.Assignments).ThenInclude(a => a.Vendor)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ShipmentStatus>(status, true, out var st))
            query = query.Where(s => s.Status == st);

        return await query
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id,
                s.TrackingNumber,
                s.SalesOrderId,
                s.CustomerId,
                CustomerName = s.Customer.CompanyName,
                WarehouseName = s.Warehouse != null ? s.Warehouse.Name : null,
                s.OriginCity,
                s.DestinationCity,
                s.WeightKg,
                s.RequiresExternalCarrier,
                Status = s.Status.ToString(),
                s.ExternalCarrierName,
                s.ExternalCarrierRef,
                s.ScheduledPickupDate,
                s.DispatchedAt,
                s.EstimatedDeliveryDate,
                s.ActualDeliveryDate,
                s.ExceptionReason,
                Assignments = s.Assignments.Where(a => a.IsActive).Select(a => new
                {
                    DriverName = a.Driver != null ? a.Driver.Employee.FullName : null,
                    VendorName = a.Vendor != null ? a.Vendor.Name : null,
                    a.AssignedAt
                }),
                TrackingHistory = s.TrackingHistory.OrderBy(t => t.RecordedAt).Select(t => new
                {
                    Status = t.Status.ToString(),
                    t.Location,
                    t.Notes,
                    t.RecordedAt
                })
            })
            .ToListAsync(ct);
    }

    public async Task<Shipment> CreateFromSalesOrderAsync(CreateShipmentFromOrderRequest req, CancellationToken ct = default)
    {
        var order = await _db.SalesOrders.Include(o => o.Customer).Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == req.SalesOrderId, ct)
            ?? throw new DomainException("Sales order not found.", "NOT_FOUND");

        if (order.Shipment != null)
            throw new DomainException("A shipment already exists for this sales order.", "ALREADY_EXISTS");

        var warehouse = await _db.Warehouses.FindAsync([req.WarehouseId], ct)
            ?? throw new DomainException("Warehouse not found.", "NOT_FOUND");

        var count = await _db.Shipments.CountAsync(ct) + 1;
        var shipment = new Shipment
        {
            TrackingNumber = $"SHP-2026-{count:D4}",
            SalesOrderId = order.Id,
            CustomerId = order.CustomerId,
            WarehouseId = warehouse.Id,
            OriginCity = order.OriginCity,
            DestinationCity = order.DestinationCity,
            WeightKg = order.WeightKg,
            RequiresExternalCarrier = req.RequiresExternalCarrier,
            Status = ShipmentStatus.Created,
            ScheduledPickupDate = req.ScheduledPickupDate ?? DateTime.UtcNow.AddDays(1),
            EstimatedDeliveryDate = req.EstimatedDeliveryDate ?? order.RequestedDeliveryDate,
            CreatedBy = _currentUser.Username
        };

        shipment.TrackingHistory.Add(new ShipmentTracking
        {
            Status = ShipmentStatus.Created,
            Location = warehouse.City,
            Notes = $"Shipment created from Sales Order {order.OrderNumber}",
            RecordedAt = DateTime.UtcNow,
            CreatedBy = _currentUser.Username
        });

        order.Status = SalesOrderStatus.InProgress;
        _db.Shipments.Add(shipment);
        _audit.AddAudit("CreateShipment", "Shipment", shipment.TrackingNumber, $"Created from {order.OrderNumber} at {warehouse.Code}");
        await _db.SaveChangesAsync(ct);

        if (req.RequiresExternalCarrier)
        {
            var procDeptId = await _db.Departments.Where(d => d.Code == "PROC").Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
            await _audit.NotifyAsync(
                NotificationType.WorkflowUpdate,
                $"External Carrier Needed: {shipment.TrackingNumber}",
                $"Shipment {shipment.TrackingNumber} ({shipment.OriginCity} -> {shipment.DestinationCity}) requires external carrier procurement.",
                targetDepartmentId: procDeptId,
                relatedEntityType: "Shipment",
                relatedEntityId: shipment.Id,
                ct: ct);
        }

        return shipment;
    }

    public async Task<Shipment> CheckWarehouseAvailabilityAsync(int shipmentId, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.Warehouse).Include(s => s.TrackingHistory)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
            ?? throw new DomainException("Shipment not found.", "NOT_FOUND");

        if (shipment.Warehouse == null)
            throw new DomainException("Shipment has no assigned warehouse.", "NO_WAREHOUSE");

        var remainingCapacity = shipment.Warehouse.CapacityUnits - shipment.Warehouse.UsedUnits;
        if (remainingCapacity <= 0)
            throw new DomainException($"Warehouse {shipment.Warehouse.Code} has no available capacity.", "WAREHOUSE_FULL");

        shipment.TransitionTo(
            ShipmentStatus.WarehouseChecked,
            shipment.Warehouse.City,
            $"Warehouse {shipment.Warehouse.Code} capacity verified ({remainingCapacity} units available).",
            _currentUser.Username);

        _audit.AddAudit("WarehouseCheck", "Shipment", shipment.TrackingNumber, $"Verified warehouse {shipment.Warehouse.Code}");
        await _db.SaveChangesAsync(ct);
        return shipment;
    }

    public async Task<Shipment> AssignCarrierAndDriverAsync(int shipmentId, AssignShipmentRequest req, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.TrackingHistory).Include(s => s.Assignments)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
            ?? throw new DomainException("Shipment not found.", "NOT_FOUND");

        if (req.DriverId == null && req.VendorId == null && string.IsNullOrWhiteSpace(req.ExternalCarrierCode))
            throw new DomainException("Either DriverId, VendorId, or ExternalCarrierCode must be provided.", "INVALID_ASSIGNMENT");

        if (req.DriverId.HasValue)
        {
            var driver = await _db.Drivers.FindAsync([req.DriverId.Value], ct)
                ?? throw new DomainException("Driver not found.", "NOT_FOUND");
            driver.Status = DriverStatus.OnTrip;
        }

        if (!string.IsNullOrWhiteSpace(req.ExternalCarrierCode))
        {
            var adapter = _carrierAdapters.FirstOrDefault(a =>
                a.ProviderCode.Equals(req.ExternalCarrierCode, StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException($"Carrier adapter '{req.ExternalCarrierCode}' is not registered.", "ADAPTER_NOT_FOUND");

            var booking = await adapter.BookShipmentAsync(new CarrierBookingRequest(
                shipment.TrackingNumber, shipment.OriginCity, shipment.DestinationCity, shipment.WeightKg), ct);

            shipment.ExternalCarrierName = booking.CarrierName;
            shipment.ExternalCarrierRef = booking.ExternalReference;
        }

        _db.ShipmentAssignments.Add(new ShipmentAssignment
        {
            ShipmentId = shipment.Id,
            DriverId = req.DriverId,
            VendorId = req.VendorId,
            AssignmentNotes = req.AssignmentNotes,
            CreatedBy = _currentUser.Username
        });

        shipment.TransitionTo(
            ShipmentStatus.CarrierAssigned,
            shipment.OriginCity,
            $"Assigned carrier/driver. {req.AssignmentNotes} {(shipment.ExternalCarrierRef != null ? $"Ref: {shipment.ExternalCarrierRef}" : "")}".Trim(),
            _currentUser.Username);

        _audit.AddAudit("AssignShipment", "Shipment", shipment.TrackingNumber, $"DriverId={req.DriverId}, VendorId={req.VendorId}, Carrier={req.ExternalCarrierCode}");
        await _db.SaveChangesAsync(ct);
        return shipment;
    }

    public async Task<Shipment> DispatchFromWarehouseAsync(int shipmentId, DispatchShipmentRequest req, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.TrackingHistory).Include(s => s.Warehouse).Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
            ?? throw new DomainException("Shipment not found.", "NOT_FOUND");

        if (req.InventoryItemId.HasValue && req.QuantityUsed > 0)
        {
            var item = await _db.InventoryItems.FindAsync([req.InventoryItemId.Value], ct)
                ?? throw new DomainException("Inventory item not found.", "NOT_FOUND");

            if (item.AvailableQuantity < req.QuantityUsed)
                throw new DomainException($"Insufficient stock for {item.Sku}. Available: {item.AvailableQuantity}.", "INSUFFICIENT_STOCK");

            item.QuantityOnHand -= req.QuantityUsed;

            _db.InventoryMovements.Add(new InventoryMovement
            {
                InventoryItemId = item.Id,
                WarehouseId = item.WarehouseId,
                ShipmentId = shipment.Id,
                MovementType = InventoryMovementType.Outbound,
                Quantity = req.QuantityUsed,
                ReferenceNumber = shipment.TrackingNumber,
                Notes = $"Packaging/goods dispatched for {shipment.TrackingNumber}: {req.Notes}",
                CreatedBy = _currentUser.Username
            });
        }

        shipment.TransitionTo(ShipmentStatus.Dispatched, req.Location, req.Notes, _currentUser.Username);
        _audit.AddAudit("DispatchShipment", "Shipment", shipment.TrackingNumber, $"Dispatched from {req.Location}");
        await _db.SaveChangesAsync(ct);

        await _audit.NotifyAsync(
            NotificationType.ShipmentAlert,
            $"Shipment Dispatched: {shipment.TrackingNumber}",
            $"Shipment {shipment.TrackingNumber} for {shipment.Customer.CompanyName} has been dispatched.",
            emailTo: shipment.Customer.Email,
            relatedEntityType: "Shipment",
            relatedEntityId: shipment.Id,
            ct: ct);

        return shipment;
    }

    public async Task<Shipment> UpdateStatusAsync(int shipmentId, UpdateShipmentStatusRequest req, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments
            .Include(s => s.TrackingHistory)
            .Include(s => s.Customer)
            .Include(s => s.SalesOrder)
            .Include(s => s.Assignments).ThenInclude(a => a.Driver)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
            ?? throw new DomainException("Shipment not found.", "NOT_FOUND");

        shipment.TransitionTo(req.NextStatus, req.Location, req.Notes, _currentUser.Username);

        if (req.NextStatus == ShipmentStatus.Delivered)
        {
            shipment.DeliveryConfirmationNote = req.Notes;
            shipment.SalesOrder.Status = SalesOrderStatus.Completed;
            foreach (var a in shipment.Assignments.Where(a => a.Driver != null))
                a.Driver!.Status = DriverStatus.Available;
        }

        _audit.AddAudit("UpdateShipmentStatus", "Shipment", shipment.TrackingNumber, $"Status -> {req.NextStatus} at {req.Location}: {req.Notes}");
        await _db.SaveChangesAsync(ct);

        if (req.NextStatus is ShipmentStatus.Delayed or ShipmentStatus.Exception)
        {
            var mgmtDeptId = await _db.Departments.Where(d => d.Code == "MGMT").Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
            await _audit.NotifyAsync(
                NotificationType.DelayException,
                $"Shipment {req.NextStatus}: {shipment.TrackingNumber}",
                $"Alert on {shipment.TrackingNumber} at {req.Location}: {req.Notes}",
                targetDepartmentId: mgmtDeptId,
                relatedEntityType: "Shipment",
                relatedEntityId: shipment.Id,
                ct: ct);
        }
        else if (req.NextStatus == ShipmentStatus.Delivered)
        {
            var finDeptId = await _db.Departments.Where(d => d.Code == "FIN").Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
            await _audit.NotifyAsync(
                NotificationType.ShipmentAlert,
                $"Delivered: {shipment.TrackingNumber}",
                $"Shipment {shipment.TrackingNumber} delivered. Ready for Finance customer invoicing.",
                targetDepartmentId: finDeptId,
                emailTo: shipment.Customer.Email,
                relatedEntityType: "Shipment",
                relatedEntityId: shipment.Id,
                ct: ct);
        }

        return shipment;
    }
}
