using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Approvals;

public record ApprovalDecisionRequest(bool Approved, string Comments);

public class ApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly AuditAndNotificationService _audit;

    public ApprovalService(IApplicationDbContext db, ICurrentUserService currentUser, AuditAndNotificationService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<ApprovalRequest> SubmitForApprovalAsync(
        ApprovalEntityType entityType,
        int entityId,
        string entityReference,
        int departmentId,
        decimal amount,
        string summary,
        CancellationToken ct = default)
    {
        var policies = await _db.ApprovalPolicies
            .Where(p => p.EntityType == entityType && p.DepartmentId == departmentId && p.IsActive && amount >= p.MinAmountThreshold)
            .ToListAsync(ct);
        var policy = policies.OrderByDescending(p => p.MinAmountThreshold).FirstOrDefault();

        var requiredRoleId = policy?.RequiredRoleId
            ?? await _db.Roles.Where(r => r.Name == "Manager").Select(r => r.Id).FirstAsync(ct);

        var req = new ApprovalRequest
        {
            EntityType = entityType,
            EntityId = entityId,
            EntityReference = entityReference,
            RequestedByUserId = _currentUser.UserId ?? 1,
            DepartmentId = departmentId,
            RequiredRoleId = requiredRoleId,
            Amount = amount,
            Status = ApprovalStatus.Pending,
            Summary = summary,
            CreatedBy = _currentUser.Username
        };

        _db.ApprovalRequests.Add(req);
        _audit.AddAudit("SubmitApproval", entityType.ToString(), entityId.ToString(), $"Submitted {entityReference} for approval (Amount: {amount:C})");
        await _db.SaveChangesAsync(ct);

        var mgmtDeptId = await _db.Departments.Where(d => d.Code == "MGMT").Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
        await _audit.NotifyAsync(
            NotificationType.ApprovalRequired,
            $"Approval Required: {entityReference}",
            $"{entityType} {entityReference} (${amount:N2}) requires approval.",
            targetDepartmentId: mgmtDeptId,
            relatedEntityType: entityType.ToString(),
            relatedEntityId: entityId,
            ct: ct);

        return req;
    }

    public async Task<object> GetPendingApprovalsAsync(CancellationToken ct = default)
    {
        var query = _db.ApprovalRequests.Include(a => a.History).AsQueryable();
        if (_currentUser.Role is not ("Admin" or "Manager") && _currentUser.DepartmentId.HasValue)
            query = query.Where(a => a.DepartmentId == _currentUser.DepartmentId.Value);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new
            {
                a.Id,
                EntityType = a.EntityType.ToString(),
                a.EntityId,
                a.EntityReference,
                a.Amount,
                Status = a.Status.ToString(),
                a.Summary,
                a.CreatedAt,
                History = a.History.Select(h => new { h.ActionByName, Decision = h.Decision.ToString(), h.Comments, h.ActionAt })
            })
            .ToListAsync(ct);
    }

    public async Task<ApprovalRequest> DecideAsync(int approvalRequestId, ApprovalDecisionRequest decision, CancellationToken ct = default)
    {
        var req = await _db.ApprovalRequests.Include(a => a.History).FirstOrDefaultAsync(a => a.Id == approvalRequestId, ct)
            ?? throw new DomainException("Approval request not found.", "NOT_FOUND");

        if (req.Status != ApprovalStatus.Pending)
            throw new DomainException("Approval request has already been decided.", "ALREADY_DECIDED");

        if (decision.Approved && req.RequestedByUserId == _currentUser.UserId && _currentUser.Role != "Admin")
            throw new DomainException("Requesters cannot approve their own requests.", "SELF_APPROVAL_NOT_ALLOWED");

        var newStatus = decision.Approved ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        req.Status = newStatus;
        req.UpdatedAt = DateTime.UtcNow;

        req.History.Add(new ApprovalHistory
        {
            ApprovalRequestId = req.Id,
            ActionByUserId = _currentUser.UserId ?? 1,
            ActionByName = _currentUser.Username,
            Decision = newStatus,
            Comments = decision.Comments,
            ActionAt = DateTime.UtcNow
        });

        // Propagate decision to owning business entity
        switch (req.EntityType)
        {
            case ApprovalEntityType.Quotation:
                var quotation = await _db.Quotations.FindAsync([req.EntityId], ct)
                    ?? throw new DomainException("Quotation not found.", "NOT_FOUND");
                quotation.Status = decision.Approved ? QuotationStatus.Approved : QuotationStatus.Rejected;
                break;

            case ApprovalEntityType.PurchaseRequest:
                var pr = await _db.PurchaseRequests.FindAsync([req.EntityId], ct)
                    ?? throw new DomainException("Purchase request not found.", "NOT_FOUND");
                pr.Status = decision.Approved ? PurchaseRequestStatus.Approved : PurchaseRequestStatus.Rejected;
                break;

            case ApprovalEntityType.PurchaseOrder:
                var po = await _db.PurchaseOrders.FindAsync([req.EntityId], ct)
                    ?? throw new DomainException("Purchase order not found.", "NOT_FOUND");
                po.Status = decision.Approved ? PurchaseOrderStatus.Approved : PurchaseOrderStatus.Rejected;
                break;
        }

        _audit.AddAudit(
            decision.Approved ? "ApproveRequest" : "RejectRequest",
            req.EntityType.ToString(),
            req.EntityId.ToString(),
            $"{req.EntityReference} {newStatus} by {_currentUser.Username}: {decision.Comments}");

        await _db.SaveChangesAsync(ct);

        await _audit.NotifyAsync(
            NotificationType.WorkflowUpdate,
            $"{req.EntityReference} {newStatus}",
            $"{req.EntityType} {req.EntityReference} was {newStatus} by {_currentUser.Username}.",
            targetDepartmentId: req.DepartmentId,
            relatedEntityType: req.EntityType.ToString(),
            relatedEntityId: req.EntityId,
            ct: ct);

        return req;
    }
}
