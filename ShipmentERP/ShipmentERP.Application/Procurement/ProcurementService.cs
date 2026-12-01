using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Procurement;

public record CreateVendorRequest(string Name, VendorType VendorType, string ContactEmail, string ContactPhone, string ServiceRegions, decimal BaseRatePerKg);
public record CreateVendorContractRequest(int VendorId, string ContractNumber, DateTime StartDate, DateTime EndDate, decimal AgreedRatePerShipment, string SlaTerms);
public record CreatePurchaseRequestDto(int? ShipmentId, string Description, decimal EstimatedCost, DateTime RequiredByDate);
public record CreatePurchaseOrderDto(int? PurchaseRequestId, int VendorId, int? ShipmentId, string Description, decimal TotalAmount);
public record CreateVendorInvoiceDto(int VendorId, int PurchaseOrderId, decimal Amount, DateTime DueDate);

public class ProcurementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ApprovalService _approvals;
    private readonly AuditAndNotificationService _audit;

    public ProcurementService(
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

    public async Task<object> GetVendorsAsync(CancellationToken ct = default) =>
        await _db.Vendors.Include(v => v.Contracts)
            .Select(v => new
            {
                v.Id,
                v.VendorCode,
                v.Name,
                VendorType = v.VendorType.ToString(),
                v.ContactEmail,
                v.ContactPhone,
                v.ServiceRegions,
                v.BaseRatePerKg,
                v.PerformanceScore,
                v.IsActive,
                ContractsCount = v.Contracts.Count
            }).ToListAsync(ct);

    public async Task<Vendor> CreateVendorAsync(CreateVendorRequest req, CancellationToken ct = default)
    {
        var count = await _db.Vendors.CountAsync(ct) + 2001;
        var vendor = new Vendor
        {
            VendorCode = $"VEND-{count}",
            Name = req.Name,
            VendorType = req.VendorType,
            ContactEmail = req.ContactEmail,
            ContactPhone = req.ContactPhone,
            ServiceRegions = req.ServiceRegions,
            BaseRatePerKg = req.BaseRatePerKg,
            CreatedBy = _currentUser.Username
        };
        _db.Vendors.Add(vendor);
        _audit.AddAudit("CreateVendor", "Vendor", vendor.VendorCode, $"Registered vendor {req.Name}");
        await _db.SaveChangesAsync(ct);
        return vendor;
    }

    public async Task<object> GetPurchaseRequestsAsync(CancellationToken ct = default) =>
        await _db.PurchaseRequests.Include(p => p.Shipment)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.RequestNumber,
                p.ShipmentId,
                TrackingNumber = p.Shipment != null ? p.Shipment.TrackingNumber : null,
                p.Description,
                p.EstimatedCost,
                Status = p.Status.ToString(),
                p.RequiredByDate
            }).ToListAsync(ct);

    public async Task<PurchaseRequest> CreatePurchaseRequestAsync(CreatePurchaseRequestDto req, CancellationToken ct = default)
    {
        var procDeptId = await _db.Departments.Where(d => d.Code == "PROC").Select(d => d.Id).FirstAsync(ct);
        var count = await _db.PurchaseRequests.CountAsync(ct) + 1;
        var pr = new PurchaseRequest
        {
            RequestNumber = $"PR-2026-{count:D4}",
            ShipmentId = req.ShipmentId,
            DepartmentId = procDeptId,
            Description = req.Description,
            EstimatedCost = req.EstimatedCost,
            RequiredByDate = req.RequiredByDate,
            Status = PurchaseRequestStatus.Draft,
            CreatedBy = _currentUser.Username
        };
        _db.PurchaseRequests.Add(pr);
        _audit.AddAudit("CreatePurchaseRequest", "PurchaseRequest", pr.RequestNumber, req.Description);
        await _db.SaveChangesAsync(ct);
        return pr;
    }

    public async Task<object> GetPurchaseOrdersAsync(CancellationToken ct = default) =>
        await _db.PurchaseOrders.Include(po => po.Vendor).Include(po => po.Shipment)
            .OrderByDescending(po => po.OrderDate)
            .Select(po => new
            {
                po.Id,
                po.PoNumber,
                po.VendorId,
                VendorName = po.Vendor.Name,
                po.ShipmentId,
                TrackingNumber = po.Shipment != null ? po.Shipment.TrackingNumber : null,
                po.Description,
                po.TotalAmount,
                Status = po.Status.ToString(),
                po.OrderDate
            }).ToListAsync(ct);

    public async Task<PurchaseOrder> CreatePurchaseOrderAsync(CreatePurchaseOrderDto req, CancellationToken ct = default)
    {
        var vendor = await _db.Vendors.FindAsync([req.VendorId], ct)
            ?? throw new DomainException("Vendor not found.", "NOT_FOUND");

        var count = await _db.PurchaseOrders.CountAsync(ct) + 1;
        var po = new PurchaseOrder
        {
            PoNumber = $"PO-2026-{count:D4}",
            PurchaseRequestId = req.PurchaseRequestId,
            VendorId = req.VendorId,
            ShipmentId = req.ShipmentId,
            Description = req.Description,
            TotalAmount = req.TotalAmount,
            Status = PurchaseOrderStatus.Draft,
            OrderDate = DateTime.UtcNow,
            CreatedBy = _currentUser.Username
        };
        _db.PurchaseOrders.Add(po);
        _audit.AddAudit("CreatePurchaseOrder", "PurchaseOrder", po.PoNumber, $"Created PO for {vendor.Name} (${req.TotalAmount:N2})");
        await _db.SaveChangesAsync(ct);
        return po;
    }

    public async Task<ApprovalRequest> SubmitPurchaseOrderForApprovalAsync(int poId, CancellationToken ct = default)
    {
        var po = await _db.PurchaseOrders.Include(p => p.Vendor).FirstOrDefaultAsync(p => p.Id == poId, ct)
            ?? throw new DomainException("Purchase order not found.", "NOT_FOUND");

        if (po.Status != PurchaseOrderStatus.Draft)
            throw new DomainException("Only Draft POs can be submitted for approval.", "INVALID_STATE");

        po.Status = PurchaseOrderStatus.PendingApproval;
        var procDeptId = await _db.Departments.Where(d => d.Code == "PROC").Select(d => d.Id).FirstAsync(ct);
        await _db.SaveChangesAsync(ct);

        return await _approvals.SubmitForApprovalAsync(
            ApprovalEntityType.PurchaseOrder,
            po.Id,
            po.PoNumber,
            procDeptId,
            po.TotalAmount,
            $"PO for {po.Vendor.Name}: {po.Description}",
            ct);
    }

    public async Task<object> GetVendorContractsAsync(CancellationToken ct = default) =>
        await _db.VendorContracts.Include(c => c.Vendor)
            .OrderByDescending(c => c.StartDate)
            .Select(c => new
            {
                c.Id,
                c.ContractNumber,
                VendorName = c.Vendor.Name,
                c.StartDate,
                c.EndDate,
                c.AgreedRatePerShipment,
                c.SlaTerms,
                c.IsActive
            }).ToListAsync(ct);

    public async Task<VendorContract> CreateVendorContractAsync(CreateVendorContractRequest req, CancellationToken ct = default)
    {
        var vendor = await _db.Vendors.FindAsync([req.VendorId], ct)
            ?? throw new DomainException("Vendor not found.", "NOT_FOUND");
        var contract = new VendorContract
        {
            VendorId = req.VendorId,
            ContractNumber = req.ContractNumber,
            StartDate = req.StartDate,
            EndDate = req.EndDate,
            AgreedRatePerShipment = req.AgreedRatePerShipment,
            SlaTerms = req.SlaTerms,
            CreatedBy = _currentUser.Username
        };
        _db.VendorContracts.Add(contract);
        _audit.AddAudit("CreateVendorContract", "VendorContract", req.ContractNumber, $"Contract with {vendor.Name}");
        await _db.SaveChangesAsync(ct);
        return contract;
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

    public async Task<VendorInvoice> CreateVendorInvoiceAsync(CreateVendorInvoiceDto req, CancellationToken ct = default)
    {
        var po = await _db.PurchaseOrders.FindAsync([req.PurchaseOrderId], ct)
            ?? throw new DomainException("Purchase order not found.", "NOT_FOUND");
        var count = await _db.VendorInvoices.CountAsync(ct) + 1;
        var inv = new VendorInvoice
        {
            InvoiceNumber = $"VINV-2026-{count:D4}",
            VendorId = req.VendorId,
            PurchaseOrderId = req.PurchaseOrderId,
            Amount = req.Amount,
            PaidAmount = 0m,
            InvoiceDate = DateTime.UtcNow,
            DueDate = req.DueDate,
            Status = InvoiceStatus.Issued,
            CreatedBy = _currentUser.Username
        };
        _db.VendorInvoices.Add(inv);
        _audit.AddAudit("CreateVendorInvoice", "VendorInvoice", inv.InvoiceNumber, $"Vendor invoice for PO {po.PoNumber}");
        await _db.SaveChangesAsync(ct);
        return inv;
    }
}
