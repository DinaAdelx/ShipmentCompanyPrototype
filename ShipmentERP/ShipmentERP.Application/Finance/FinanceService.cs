using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Finance;

public record GenerateCustomerInvoiceRequest(int ShipmentId, decimal TaxRatePercent = 8.0m);
public record RecordCustomerPaymentRequest(int CustomerInvoiceId, decimal Amount, PaymentMethod Method, string Notes);
public record RecordVendorPaymentRequest(int VendorInvoiceId, decimal Amount, PaymentMethod Method, string Notes);
public record RecordExpenseRequest(int? ShipmentId, int? VendorId, string Category, string Description, decimal Amount);

public class FinanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly AuditAndNotificationService _audit;
    private readonly IPaymentGatewayAdapter _paymentGateway;

    public FinanceService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        AuditAndNotificationService audit,
        IPaymentGatewayAdapter paymentGateway)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _paymentGateway = paymentGateway;
    }

    public async Task<object> GetCustomerInvoicesAsync(CancellationToken ct = default) =>
        await _db.CustomerInvoices.Include(i => i.Customer).Include(i => i.Shipment)
            .OrderByDescending(i => i.IssuedDate)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                CustomerName = i.Customer.CompanyName,
                TrackingNumber = i.Shipment.TrackingNumber,
                i.SubTotal,
                i.TaxAmount,
                i.TotalAmount,
                i.PaidAmount,
                Balance = i.TotalAmount - i.PaidAmount,
                Status = i.Status.ToString(),
                i.IssuedDate,
                i.DueDate
            }).ToListAsync(ct);

    public async Task<CustomerInvoice> GenerateCustomerInvoiceAsync(GenerateCustomerInvoiceRequest req, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.SalesOrder).Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == req.ShipmentId, ct)
            ?? throw new DomainException("Shipment not found.", "NOT_FOUND");

        var existing = await _db.CustomerInvoices.FirstOrDefaultAsync(i => i.ShipmentId == req.ShipmentId, ct);
        if (existing != null)
            throw new DomainException($"Invoice {existing.InvoiceNumber} already exists for this shipment.", "ALREADY_INVOICED");

        var subTotal = shipment.SalesOrder.TotalAmount;
        var tax = Math.Round(subTotal * (req.TaxRatePercent / 100m), 2);
        var count = await _db.CustomerInvoices.CountAsync(ct) + 1;

        var invoice = new CustomerInvoice
        {
            InvoiceNumber = $"INV-2026-{count:D4}",
            CustomerId = shipment.CustomerId,
            ShipmentId = shipment.Id,
            SubTotal = subTotal,
            TaxAmount = tax,
            TotalAmount = subTotal + tax,
            PaidAmount = 0m,
            IssuedDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            Status = InvoiceStatus.Issued,
            CreatedBy = _currentUser.Username
        };

        _db.CustomerInvoices.Add(invoice);
        _audit.AddAudit("GenerateInvoice", "CustomerInvoice", invoice.InvoiceNumber, $"Generated for {shipment.TrackingNumber} (${invoice.TotalAmount:N2})");
        await _db.SaveChangesAsync(ct);

        await _audit.NotifyAsync(
            NotificationType.FinanceAlert,
            $"Invoice Issued: {invoice.InvoiceNumber}",
            $"Invoice {invoice.InvoiceNumber} for ${invoice.TotalAmount:N2} issued to {shipment.Customer.CompanyName}.",
            emailTo: shipment.Customer.Email,
            relatedEntityType: "CustomerInvoice",
            relatedEntityId: invoice.Id,
            ct: ct);

        return invoice;
    }

    public async Task<Payment> RecordCustomerPaymentAsync(RecordCustomerPaymentRequest req, CancellationToken ct = default)
    {
        var invoice = await _db.CustomerInvoices.FindAsync([req.CustomerInvoiceId], ct)
            ?? throw new DomainException("Invoice not found.", "NOT_FOUND");

        if (invoice.Status is InvoiceStatus.Cancelled or InvoiceStatus.Paid)
            throw new DomainException($"Cannot record payment for an invoice with status '{invoice.Status}'.", "INVALID_INVOICE_STATUS");

        var remainingBalance = invoice.TotalAmount - invoice.PaidAmount;
        if (req.Amount <= 0)
            throw new DomainException("Payment amount must be greater than zero.", "INVALID_AMOUNT");
        if (req.Amount > remainingBalance)
            throw new DomainException($"Payment amount ({req.Amount:N2}) exceeds remaining balance ({remainingBalance:N2}).", "OVERPAYMENT_NOT_ALLOWED");

        string gatewayRef = $"PAY-REC-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        if (req.Method == PaymentMethod.OnlineGateway)
        {
            var gw = await _paymentGateway.ChargeAsync(new PaymentGatewayRequest(invoice.InvoiceNumber, req.Amount, invoice.Currency, req.Method.ToString()), ct);
            if (!gw.Success) throw new DomainException(gw.Message, "PAYMENT_FAILED");
            gatewayRef = gw.TransactionId;
        }

        invoice.PaidAmount += req.Amount;
        invoice.Status = invoice.PaidAmount >= invoice.TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;

        var payment = new Payment
        {
            PaymentReference = gatewayRef,
            PaymentType = PaymentType.CustomerReceipt,
            PaymentMethod = req.Method,
            CustomerInvoiceId = invoice.Id,
            Amount = req.Amount,
            PaymentDate = DateTime.UtcNow,
            Notes = req.Notes,
            CreatedBy = _currentUser.Username
        };

        _db.Payments.Add(payment);
        _audit.AddAudit("RecordPayment", "CustomerInvoice", invoice.InvoiceNumber, $"Received ${req.Amount:N2} ({req.Method})");
        await _db.SaveChangesAsync(ct);
        return payment;
    }

    public async Task<object> GetVendorInvoicesAsync(CancellationToken ct = default) =>
        await _db.VendorInvoices.Include(v => v.Vendor).Include(v => v.PurchaseOrder)
            .OrderByDescending(v => v.InvoiceDate)
            .Select(v => new
            {
                v.Id,
                v.InvoiceNumber,
                VendorName = v.Vendor.Name,
                PoNumber = v.PurchaseOrder.PoNumber,
                v.Amount,
                v.PaidAmount,
                Balance = v.Amount - v.PaidAmount,
                Status = v.Status.ToString(),
                v.InvoiceDate,
                v.DueDate
            }).ToListAsync(ct);

    public async Task<Payment> RecordVendorPaymentAsync(RecordVendorPaymentRequest req, CancellationToken ct = default)
    {
        var invoice = await _db.VendorInvoices.FindAsync([req.VendorInvoiceId], ct)
            ?? throw new DomainException("Vendor invoice not found.", "NOT_FOUND");
        if (invoice.Status is InvoiceStatus.Cancelled or InvoiceStatus.Paid)
            throw new DomainException($"Cannot record payment for an invoice with status '{invoice.Status}'.", "INVALID_INVOICE_STATUS");

        var remainingBalance = invoice.Amount - invoice.PaidAmount;
        if (req.Amount <= 0)
            throw new DomainException("Payment amount must be greater than zero.", "INVALID_AMOUNT");
        if (req.Amount > remainingBalance)
            throw new DomainException($"Payment amount ({req.Amount:N2}) exceeds remaining balance ({remainingBalance:N2}).", "OVERPAYMENT_NOT_ALLOWED");

        invoice.PaidAmount += req.Amount;
        invoice.Status = invoice.PaidAmount >= invoice.Amount ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;

        var payment = new Payment
        {
            PaymentReference = $"PAY-VND-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            PaymentType = PaymentType.VendorDisbursement,
            PaymentMethod = req.Method,
            VendorInvoiceId = invoice.Id,
            Amount = req.Amount,
            PaymentDate = DateTime.UtcNow,
            Notes = req.Notes,
            CreatedBy = _currentUser.Username
        };

        _db.Payments.Add(payment);
        _audit.AddAudit("RecordVendorPayment", "VendorInvoice", invoice.InvoiceNumber, $"Disbursed ${req.Amount:N2} ({req.Method})");
        await _db.SaveChangesAsync(ct);
        return payment;
    }

    public async Task<object> GetExpensesAsync(CancellationToken ct = default) =>
        await _db.Expenses.Include(e => e.Shipment).Include(e => e.Vendor).Include(e => e.Department)
            .OrderByDescending(e => e.ExpenseDate)
            .Select(e => new
            {
                e.Id,
                e.ExpenseNumber,
                TrackingNumber = e.Shipment != null ? e.Shipment.TrackingNumber : null,
                VendorName = e.Vendor != null ? e.Vendor.Name : null,
                Department = e.Department.Name,
                e.Category,
                e.Description,
                e.Amount,
                e.ExpenseDate
            }).ToListAsync(ct);

    public async Task<Expense> RecordExpenseAsync(RecordExpenseRequest req, CancellationToken ct = default)
    {
        var opsDeptId = await _db.Departments.Where(d => d.Code == "OPS").Select(d => d.Id).FirstAsync(ct);
        var count = await _db.Expenses.CountAsync(ct) + 1;
        var expense = new Expense
        {
            ExpenseNumber = $"EXP-2026-{count:D4}",
            ShipmentId = req.ShipmentId,
            VendorId = req.VendorId,
            DepartmentId = _currentUser.DepartmentId ?? opsDeptId,
            Category = req.Category,
            Description = req.Description,
            Amount = req.Amount,
            ExpenseDate = DateTime.UtcNow,
            CreatedBy = _currentUser.Username
        };

        _db.Expenses.Add(expense);
        _audit.AddAudit("RecordExpense", "Expense", expense.ExpenseNumber, $"{req.Category}: ${req.Amount:N2}");
        await _db.SaveChangesAsync(ct);
        return expense;
    }

    public async Task<object> GetShipmentProfitabilityAsync(int shipmentId, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.SalesOrder).FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
            ?? throw new DomainException("Shipment not found.", "NOT_FOUND");

        var invoiceTotals = await _db.CustomerInvoices
            .Where(i => i.ShipmentId == shipmentId && i.Status != InvoiceStatus.Cancelled)
            .Select(i => i.SubTotal)
            .ToListAsync(ct);
        var revenue = invoiceTotals.Count > 0 ? invoiceTotals.Sum() : shipment.SalesOrder.TotalAmount;

        var expenseTotals = await _db.Expenses
            .Where(e => e.ShipmentId == shipmentId)
            .Select(e => e.Amount)
            .ToListAsync(ct);
        var totalExpenses = expenseTotals.Sum();

        var profit = revenue - totalExpenses;
        var marginPercent = revenue > 0 ? Math.Round(profit / revenue * 100m, 2) : 0m;

        return new
        {
            shipment.Id,
            shipment.TrackingNumber,
            Revenue = revenue,
            TotalExpenses = totalExpenses,
            Profit = profit,
            MarginPercent = marginPercent
        };
    }
}
