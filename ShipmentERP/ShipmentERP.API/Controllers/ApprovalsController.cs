using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Approvals;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ApprovalsController : ControllerBase
{
    private readonly ApprovalService _approvals;
    public ApprovalsController(ApprovalService approvals) => _approvals = approvals;

    [HttpGet]
    [Authorize(Policy = "ApprovalsViewAccess")]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await _approvals.GetPendingApprovalsAsync(ct));

    [HttpPost("{id:int}/decide")]
    [Authorize(Policy = "ApprovalAccess")]
    public async Task<IActionResult> Decide(int id, [FromBody] ApprovalDecisionRequest req, CancellationToken ct) =>
        Ok(await _approvals.DecideAsync(id, req, ct));
}
