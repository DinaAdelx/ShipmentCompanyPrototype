using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Entities;

public class Vendor : BaseEntity
{
    public string VendorCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public VendorType VendorType { get; set; } = VendorType.Carrier;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ServiceRegions { get; set; } = string.Empty;
    public decimal BaseRatePerKg { get; set; }
    public decimal PerformanceScore { get; set; } = 95.0m; // 0-100
    public bool IsActive { get; set; } = true;

    public ICollection<VendorContract> Contracts { get; set; } = new List<VendorContract>();
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
    public ICollection<VendorInvoice> Invoices { get; set; } = new List<VendorInvoice>();
}

public class VendorContract : BaseEntity
{
    public int VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public string ContractNumber { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal AgreedRatePerShipment { get; set; }
    public string SlaTerms { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class PurchaseRequest : BaseEntity
{
    public string RequestNumber { get; set; } = string.Empty;
    public int? ShipmentId { get; set; }
    public Shipment? Shipment { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public PurchaseRequestStatus Status { get; set; } = PurchaseRequestStatus.Draft;
    public DateTime RequiredByDate { get; set; }

    public PurchaseOrder? PurchaseOrder { get; set; }
}

public class PurchaseOrder : BaseEntity
{
    public string PoNumber { get; set; } = string.Empty;
    public int? PurchaseRequestId { get; set; }
    public PurchaseRequest? PurchaseRequest { get; set; }
    public int VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public int? ShipmentId { get; set; }
    public Shipment? Shipment { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }

    public ICollection<VendorInvoice> VendorInvoices { get; set; } = new List<VendorInvoice>();
}

public class VendorInvoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public int VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;
}
