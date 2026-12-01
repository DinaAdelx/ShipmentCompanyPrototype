using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Auth;

public record LoginRequest(string Username, string Password);
public record LoginResponse(string Token, int UserId, string Username, string FullName, string Role, string Department, int DepartmentId, IEnumerable<string> Permissions);
public record CreateUserRequest(string Username, string Email, string Password, string FullName, int RoleId, int DepartmentId);
public record CreateDepartmentRequest(string Code, string Name, string Description);
public record CreateApprovalPolicyRequest(ApprovalEntityType EntityType, int DepartmentId, int RequiredRoleId, decimal MinAmountThreshold);

public class AuthAndAdminService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly ICurrentUserService _currentUser;
    private readonly AuditAndNotificationService _audit;

    public AuthAndAdminService(
        IApplicationDbContext db,
        IPasswordHasher hasher,
        IJwtTokenService jwt,
        ICurrentUserService currentUser,
        AuditAndNotificationService audit)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var user = await _db.Users
            .Include(u => u.Role).ThenInclude(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Username == req.Username && u.IsActive, ct);

        if (user is null || !_hasher.Verify(req.Password, user.PasswordHash))
            throw new DomainException("Invalid username or password.", "AUTH_INVALID");

        user.LastLoginAt = DateTime.UtcNow;
        var permissions = user.Role.RolePermissions.Select(rp => rp.Permission.Code).ToList();
        var token = _jwt.GenerateToken(user, permissions);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Username = user.Username,
            Department = user.Department.Name,
            Action = "Login",
            EntityName = "User",
            EntityId = user.Id.ToString(),
            Details = $"User '{user.Username}' logged in."
        });
        await _db.SaveChangesAsync(ct);

        return new LoginResponse(token, user.Id, user.Username, user.FullName, user.Role.Name, user.Department.Name, user.DepartmentId, permissions);
    }

    public async Task<object> GetUsersAsync(CancellationToken ct = default) =>
        await _db.Users.Include(u => u.Role).Include(u => u.Department)
            .Select(u => new { u.Id, u.Username, u.Email, u.FullName, Role = u.Role.Name, u.RoleId, Department = u.Department.Name, u.DepartmentId, u.IsActive, u.LastLoginAt })
            .ToListAsync(ct);

    public async Task<User> CreateUserAsync(CreateUserRequest req, CancellationToken ct = default)
    {
        if (await _db.Users.AnyAsync(u => u.Username == req.Username || u.Email == req.Email, ct))
            throw new DomainException("Username or Email already exists.", "DUPLICATE_USER");

        var user = new User
        {
            Username = req.Username,
            Email = req.Email,
            PasswordHash = _hasher.Hash(req.Password),
            FullName = req.FullName,
            RoleId = req.RoleId,
            DepartmentId = req.DepartmentId,
            IsActive = true
        };
        _db.Users.Add(user);
        _audit.AddAudit("CreateUser", "User", req.Username, $"Created user {req.Username}");
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<object> GetDepartmentsAsync(CancellationToken ct = default)
    {
        var query = _db.Departments.AsQueryable();
        if (_currentUser.Role is not ("Admin" or "Manager" or "HROfficer") && _currentUser.DepartmentId.HasValue)
            query = query.Where(d => d.Id == _currentUser.DepartmentId.Value);

        return await query.Select(d => new { d.Id, d.Code, d.Name, d.Description, d.IsActive }).ToListAsync(ct);
    }

    public async Task<Department> CreateDepartmentAsync(CreateDepartmentRequest req, CancellationToken ct = default)
    {
        var companyId = await _db.Companies.Select(c => c.Id).FirstOrDefaultAsync(ct);
        var dept = new Department { CompanyId = companyId, Code = req.Code, Name = req.Name, Description = req.Description };
        _db.Departments.Add(dept);
        _audit.AddAudit("CreateDepartment", "Department", req.Code, $"Created department {req.Name}");
        await _db.SaveChangesAsync(ct);
        return dept;
    }

    public async Task<object> GetRolesAsync(CancellationToken ct = default) =>
        await _db.Roles.Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .Select(r => new { r.Id, r.Name, r.Description, Permissions = r.RolePermissions.Select(rp => rp.Permission.Code) })
            .ToListAsync(ct);

    public async Task<object> GetApprovalPoliciesAsync(CancellationToken ct = default) =>
        await _db.ApprovalPolicies.Include(p => p.Department).Include(p => p.RequiredRole)
            .Select(p => new { p.Id, EntityType = p.EntityType.ToString(), Department = p.Department.Name, RequiredRole = p.RequiredRole.Name, p.MinAmountThreshold, p.IsActive })
            .ToListAsync(ct);

    public async Task<ApprovalPolicy> CreateApprovalPolicyAsync(CreateApprovalPolicyRequest req, CancellationToken ct = default)
    {
        var policy = new ApprovalPolicy
        {
            EntityType = req.EntityType,
            DepartmentId = req.DepartmentId,
            RequiredRoleId = req.RequiredRoleId,
            MinAmountThreshold = req.MinAmountThreshold
        };
        _db.ApprovalPolicies.Add(policy);
        _audit.AddAudit("CreateApprovalPolicy", "ApprovalPolicy", req.EntityType.ToString(), $"Threshold: {req.MinAmountThreshold}");
        await _db.SaveChangesAsync(ct);
        return policy;
    }

    public async Task<object> GetAuditLogsAsync(int take = 100, CancellationToken ct = default) =>
        await _db.AuditLogs.OrderByDescending(a => a.Timestamp).Take(take).ToListAsync(ct);

    public async Task<object> GetNotificationsAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.UserId;
        var deptId = _currentUser.DepartmentId;
        var isAdminOrManager = _currentUser.Role is "Admin" or "Manager";

        return await _db.Notifications
            .Where(n =>
                (n.TargetUserId != null && n.TargetUserId == userId) ||
                (n.TargetUserId == null && n.TargetDepartmentId == null) ||
                (n.TargetUserId == null && (isAdminOrManager || n.TargetDepartmentId == deptId)))
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync(ct);
    }

    public async Task MarkNotificationReadAsync(int id, CancellationToken ct = default)
    {
        var n = await _db.Notifications.FindAsync([id], ct);
        if (n == null) return;

        if (n.TargetUserId.HasValue && n.TargetUserId != _currentUser.UserId)
            throw new UnauthorizedAccessException("Cannot modify another user's private notification.");

        if (n.TargetDepartmentId.HasValue
            && n.TargetDepartmentId != _currentUser.DepartmentId
            && _currentUser.Role is not ("Admin" or "Manager"))
        {
            throw new UnauthorizedAccessException("Cannot modify another department's notification.");
        }

        n.IsRead = true;
        await _db.SaveChangesAsync(ct);
    }
}
