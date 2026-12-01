using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.HR;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HrController : ControllerBase
{
    private readonly HrService _hr;
    public HrController(HrService hr) => _hr = hr;

    [HttpGet("employees")]
    [Authorize(Policy = "HrAccess")]
    public async Task<IActionResult> GetEmployees(CancellationToken ct) => Ok(await _hr.GetEmployeesAsync(ct));

    [HttpPost("employees")]
    [Authorize(Policy = "HrAccess")]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeRequest req, CancellationToken ct) =>
        Ok(await _hr.CreateEmployeeAsync(req, ct));

    [HttpGet("drivers")]
    [Authorize(Policy = "HrOrOpsDriversAccess")]
    public async Task<IActionResult> GetDrivers(CancellationToken ct) => Ok(await _hr.GetDriversAsync(ct));
}
