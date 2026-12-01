using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Entities;

public class Warehouse : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int CapacityUnits { get; set; }
    public int UsedUnits { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
}

public class InventoryItem : BaseEntity
{
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int QuantityOnHand { get; set; }
    public int ReservedQuantity { get; set; }
    public int ReorderLevel { get; set; } = 10;
    public decimal UnitValue { get; set; }

    public int AvailableQuantity => QuantityOnHand - ReservedQuantity;
    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();
}

public class InventoryMovement : BaseEntity
{
    public int InventoryItemId { get; set; }
    public InventoryItem InventoryItem { get; set; } = null!;
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public int? ShipmentId { get; set; }
    public Shipment? Shipment { get; set; }
    public InventoryMovementType MovementType { get; set; }
    public int Quantity { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime MovementDate { get; set; } = DateTime.UtcNow;
}

public class Shipment : BaseEntity
{
    public string TrackingNumber { get; set; } = string.Empty;
    public int SalesOrderId { get; set; }
    public SalesOrder SalesOrder { get; set; } = null!;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string OriginCity { get; set; } = string.Empty;
    public string DestinationCity { get; set; } = string.Empty;
    public decimal WeightKg { get; set; }
    public bool RequiresExternalCarrier { get; set; }
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Created;
    public DateTime? ScheduledPickupDate { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime? ActualDeliveryDate { get; set; }
    public string? DeliveryConfirmationNote { get; set; }
    public string? ExceptionReason { get; set; }
    public string? ExternalCarrierName { get; set; }
    public string? ExternalCarrierRef { get; set; }

    public ICollection<ShipmentTracking> TrackingHistory { get; set; } = new List<ShipmentTracking>();
    public ICollection<ShipmentAssignment> Assignments { get; set; } = new List<ShipmentAssignment>();
    public ICollection<PurchaseRequest> PurchaseRequests { get; set; } = new List<PurchaseRequest>();
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
    public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
    public ICollection<CustomerInvoice> CustomerInvoices { get; set; } = new List<CustomerInvoice>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();

    public void TransitionTo(ShipmentStatus nextStatus, string location, string notes, string updatedBy)
    {
        ShipmentLifecycleRules.ValidateTransition(Status, nextStatus);
        Status = nextStatus;
        UpdatedAt = DateTime.UtcNow;
        if (nextStatus == ShipmentStatus.Dispatched && DispatchedAt == null)
            DispatchedAt = DateTime.UtcNow;
        if (nextStatus == ShipmentStatus.Delivered)
            ActualDeliveryDate = DateTime.UtcNow;
        if (nextStatus is ShipmentStatus.Delayed or ShipmentStatus.Exception)
            ExceptionReason = notes;

        TrackingHistory.Add(new ShipmentTracking
        {
            Shipment = this,
            Status = nextStatus,
            Location = location,
            Notes = notes,
            RecordedAt = DateTime.UtcNow,
            CreatedBy = updatedBy
        });
    }
}

public class ShipmentTracking : BaseEntity
{
    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;
    public ShipmentStatus Status { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}

public class ShipmentAssignment : BaseEntity
{
    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;
    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }
    public int? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public string AssignmentNotes { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
