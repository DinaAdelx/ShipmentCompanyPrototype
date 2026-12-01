using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Auth;
using ShipmentERP.Application.Common;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AdminController : ControllerBase
{
    private readonly AuthAndAdminService _admin;
    private readonly ICurrentUserService _currentUser;

    public AdminController(AuthAndAdminService admin, ICurrentUserService currentUser)
    {
        _admin = admin;
        _currentUser = currentUser;
    }

    [HttpGet("users")]
    [Authorize(Policy = "AdminAccess")]
    public async Task<IActionResult> GetUsers(CancellationToken ct) => Ok(await _admin.GetUsersAsync(ct));

    [HttpPost("users")]
    [Authorize(Policy = "AdminAccess")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest req, CancellationToken ct) =>
        Ok(await _admin.CreateUserAsync(req, ct));

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments(CancellationToken ct) => Ok(await _admin.GetDepartmentsAsync(ct));

    [HttpPost("departments")]
    [Authorize(Policy = "AdminAccess")]
    public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentRequest req, CancellationToken ct) =>
        Ok(await _admin.CreateDepartmentAsync(req, ct));

    [HttpGet("roles")]
    [Authorize(Policy = "AdminAccess")]
    public async Task<IActionResult> GetRoles(CancellationToken ct) => Ok(await _admin.GetRolesAsync(ct));

    [HttpGet("approval-policies")]
    [Authorize(Policy = "ApprovalAccess")]
    public async Task<IActionResult> GetApprovalPolicies(CancellationToken ct) => Ok(await _admin.GetApprovalPoliciesAsync(ct));

    [HttpPost("approval-policies")]
    [Authorize(Policy = "AdminAccess")]
    public async Task<IActionResult> CreateApprovalPolicy([FromBody] CreateApprovalPolicyRequest req, CancellationToken ct) =>
        Ok(await _admin.CreateApprovalPolicyAsync(req, ct));

    [HttpGet("audit-logs")]
    [Authorize(Policy = "ApprovalAccess")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int take = 100, CancellationToken ct = default) =>
        Ok(await _admin.GetAuditLogsAsync(take, ct));

    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications(CancellationToken ct) =>
        Ok(await _admin.GetNotificationsAsync(_currentUser.Role == "Admin" || _currentUser.Role == "Manager" ? null : _currentUser.DepartmentId, ct));

    [HttpPost("notifications/{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
    {
        await _admin.MarkNotificationReadAsync(id, ct);
        return NoContent();
    }
}
