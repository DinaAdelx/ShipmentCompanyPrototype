using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Entities;

public class CustomerInvoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime IssuedDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class Payment : BaseEntity
{
    public string PaymentReference { get; set; } = string.Empty;
    public PaymentType PaymentType { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;
    public int? CustomerInvoiceId { get; set; }
    public CustomerInvoice? CustomerInvoice { get; set; }
    public int? VendorInvoiceId { get; set; }
    public VendorInvoice? VendorInvoice { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public string Notes { get; set; } = string.Empty;
}

public class Expense : BaseEntity
{
    public string ExpenseNumber { get; set; } = string.Empty;
    public int? ShipmentId { get; set; }
    public Shipment? Shipment { get; set; }
    public int? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public string Category { get; set; } = string.Empty; // CarrierCost, Fuel, WarehouseHandling, Customs
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
}
