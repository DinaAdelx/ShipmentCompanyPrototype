using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Sales;

public record CreateCustomerRequest(string CompanyName, string TaxId, string Email, string Phone, string BillingAddress, string CreditTerms, decimal CreditLimit, string ContractSummary, string PrimaryContactName, string PrimaryContactEmail);
public record LogCommunicationRequest(int ContactId, string Note);
public record CreateQuotationRequest(int CustomerId, string OriginCity, string DestinationCity, string CargoDescription, decimal WeightKg, decimal QuotedAmount, string? Notes);
public record ConvertQuotationToOrderRequest(DateTime RequestedDeliveryDate);

public class SalesService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ApprovalService _approvals;
    private readonly AuditAndNotificationService _audit;

    public SalesService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        ApprovalService approvals,
        AuditAndNotificationService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _approvals = approvals;
        _audit = audit;
    }

    public async Task<object> GetCustomersAsync(CancellationToken ct = default) =>
        await _db.Customers.Include(c => c.Contacts)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.CustomerCode,
                c.CompanyName,
                c.Email,
                c.Phone,
                c.BillingAddress,
                c.CreditTerms,
                c.CreditLimit,
                c.ContractSummary,
                c.IsActive,
                Contacts = c.Contacts.Select(ct2 => new { ct2.Id, ct2.FullName, ct2.RoleTitle, ct2.Email, ct2.Phone, ct2.IsPrimary, ct2.LastCommunicationNote, ct2.LastContactedAt })
            })
            .ToListAsync(ct);

    public async Task<CustomerContact> LogCommunicationAsync(int customerId, LogCommunicationRequest req, CancellationToken ct = default)
    {
        var contact = await _db.CustomerContacts.FirstOrDefaultAsync(c => c.Id == req.ContactId && c.CustomerId == customerId, ct)
            ?? throw new DomainException("Customer contact not found.", "NOT_FOUND");
        contact.LastCommunicationNote = req.Note;
        contact.LastContactedAt = DateTime.UtcNow;
        contact.UpdatedAt = DateTime.UtcNow;
        _audit.AddAudit("CustomerCommunication", "CustomerContact", contact.Id.ToString(), $"Logged note for {contact.FullName}: {req.Note}");
        await _db.SaveChangesAsync(ct);
        return contact;
    }

    public async Task<Customer> CreateCustomerAsync(CreateCustomerRequest req, CancellationToken ct = default)
    {
        var count = await _db.Customers.CountAsync(ct) + 1001;
        var customer = new Customer
        {
            CustomerCode = $"CUST-{count}",
            CompanyName = req.CompanyName,
            TaxId = req.TaxId,
            Email = req.Email,
            Phone = req.Phone,
            BillingAddress = req.BillingAddress,
            CreditTerms = req.CreditTerms,
            CreditLimit = req.CreditLimit,
            ContractSummary = req.ContractSummary,
            CreatedBy = _currentUser.Username
        };
        customer.Contacts.Add(new CustomerContact
        {
            FullName = req.PrimaryContactName,
            RoleTitle = "Primary Contact",
            Email = req.PrimaryContactEmail,
            Phone = req.Phone,
            IsPrimary = true,
            LastContactedAt = DateTime.UtcNow
        });

        _db.Customers.Add(customer);
        _audit.AddAudit("CreateCustomer", "Customer", customer.CustomerCode, $"Created customer {req.CompanyName}");
        await _db.SaveChangesAsync(ct);
        return customer;
    }

    public async Task<object> GetQuotationsAsync(CancellationToken ct = default) =>
        await _db.Quotations.Include(q => q.Customer)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new
            {
                q.Id,
                q.QuotationNumber,
                q.CustomerId,
                CustomerName = q.Customer.CompanyName,
                q.OriginCity,
                q.DestinationCity,
                q.CargoDescription,
                q.WeightKg,
                q.QuotedAmount,
                q.Currency,
                Status = q.Status.ToString(),
                q.ValidUntil,
                q.CreatedAt
            })
            .ToListAsync(ct);

    public async Task<Quotation> CreateQuotationAsync(CreateQuotationRequest req, CancellationToken ct = default)
    {
        var customer = await _db.Customers.FindAsync([req.CustomerId], ct)
            ?? throw new DomainException("Customer not found.", "NOT_FOUND");

        var count = await _db.Quotations.CountAsync(ct) + 1;
        var quotation = new Quotation
        {
            QuotationNumber = $"QT-2026-{count:D4}",
            CustomerId = req.CustomerId,
            OriginCity = req.OriginCity,
            DestinationCity = req.DestinationCity,
            CargoDescription = req.CargoDescription,
            WeightKg = req.WeightKg,
            QuotedAmount = req.QuotedAmount,
            ValidUntil = DateTime.UtcNow.AddDays(30),
            Status = QuotationStatus.Draft,
            Notes = req.Notes,
            SalesRepUserId = _currentUser.UserId,
            CreatedBy = _currentUser.Username
        };

        _db.Quotations.Add(quotation);
        _audit.AddAudit("CreateQuotation", "Quotation", quotation.QuotationNumber, $"Created quotation for {customer.CompanyName} (${req.QuotedAmount:N2})");
        await _db.SaveChangesAsync(ct);
        return quotation;
    }

    public async Task<ApprovalRequest> SubmitQuotationForApprovalAsync(int quotationId, CancellationToken ct = default)
    {
        var quotation = await _db.Quotations.Include(q => q.Customer).FirstOrDefaultAsync(q => q.Id == quotationId, ct)
            ?? throw new DomainException("Quotation not found.", "NOT_FOUND");

        if (quotation.Status != QuotationStatus.Draft)
            throw new DomainException("Only Draft quotations can be submitted for approval.", "INVALID_STATE");

        quotation.Status = QuotationStatus.PendingApproval;
        var salesDeptId = await _db.Departments.Where(d => d.Code == "SALES").Select(d => d.Id).FirstAsync(ct);
        await _db.SaveChangesAsync(ct);

        return await _approvals.SubmitForApprovalAsync(
            ApprovalEntityType.Quotation,
            quotation.Id,
            quotation.QuotationNumber,
            salesDeptId,
            quotation.QuotedAmount,
            $"Quotation for {quotation.Customer.CompanyName}: {quotation.OriginCity} -> {quotation.DestinationCity}",
            ct);
    }

    public async Task<SalesOrder> ConvertQuotationToOrderAsync(int quotationId, ConvertQuotationToOrderRequest req, CancellationToken ct = default)
    {
        var quotation = await _db.Quotations.Include(q => q.SalesOrder).FirstOrDefaultAsync(q => q.Id == quotationId, ct)
            ?? throw new DomainException("Quotation not found.", "NOT_FOUND");

        if (quotation.Status != QuotationStatus.Approved)
            throw new DomainException("Quotation must be Approved before converting to a Sales Order.", "APPROVAL_REQUIRED");

        if (quotation.SalesOrder != null)
            throw new DomainException("Quotation has already been converted to a Sales Order.", "ALREADY_CONVERTED");

        var count = await _db.SalesOrders.CountAsync(ct) + 1;
        var order = new SalesOrder
        {
            OrderNumber = $"SO-2026-{count:D4}",
            QuotationId = quotation.Id,
            CustomerId = quotation.CustomerId,
            OriginCity = quotation.OriginCity,
            DestinationCity = quotation.DestinationCity,
            CargoDescription = quotation.CargoDescription,
            WeightKg = quotation.WeightKg,
            TotalAmount = quotation.QuotedAmount,
            Currency = quotation.Currency,
            OrderDate = DateTime.UtcNow,
            RequestedDeliveryDate = req.RequestedDeliveryDate,
            Status = SalesOrderStatus.Confirmed,
            CreatedBy = _currentUser.Username
        };

        quotation.Status = QuotationStatus.ConvertedToOrder;
        _db.SalesOrders.Add(order);
        _audit.AddAudit("ConvertToSalesOrder", "SalesOrder", order.OrderNumber, $"Converted {quotation.QuotationNumber} to {order.OrderNumber}");
        await _db.SaveChangesAsync(ct);

        var opsDeptId = await _db.Departments.Where(d => d.Code == "OPS").Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
        await _audit.NotifyAsync(
            NotificationType.WorkflowUpdate,
            $"New Sales Order: {order.OrderNumber}",
            $"Order {order.OrderNumber} is confirmed and ready for Operations shipment creation.",
            targetDepartmentId: opsDeptId,
            relatedEntityType: "SalesOrder",
            relatedEntityId: order.Id,
            ct: ct);

        return order;
    }

    public async Task<object> GetSalesOrdersAsync(CancellationToken ct = default) =>
        await _db.SalesOrders.Include(s => s.Customer).Include(s => s.Shipment)
            .OrderByDescending(s => s.OrderDate)
            .Select(s => new
            {
                s.Id,
                s.OrderNumber,
                s.CustomerId,
                CustomerName = s.Customer.CompanyName,
                s.OriginCity,
                s.DestinationCity,
                s.CargoDescription,
                s.WeightKg,
                s.TotalAmount,
                Status = s.Status.ToString(),
                s.OrderDate,
                s.RequestedDeliveryDate,
                HasShipment = s.Shipment != null,
                TrackingNumber = s.Shipment != null ? s.Shipment.TrackingNumber : null
            })
            .ToListAsync(ct);
}
