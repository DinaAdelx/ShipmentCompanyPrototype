using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Reporting;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly BiReportingService _bi;
    private readonly ICurrentUserService _currentUser;

    public ReportsController(BiReportingService bi, ICurrentUserService currentUser)
    {
        _bi = bi;
        _currentUser = currentUser;
    }

    private DashboardFilter ScopeFilter(DashboardFilter filter)
    {
        // Non-Admin/Manager/Finance users cannot override departmentId to query another department's expenses
        if (_currentUser.Role is not ("Admin" or "Manager" or "FinanceAccountant"))
            return filter with { DepartmentId = _currentUser.DepartmentId };
        return filter;
    }

    [HttpGet("executive")]
    [Authorize(Policy = "ExecutiveDashboardAccess")]
    public async Task<IActionResult> Executive([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Ok(await _bi.GetExecutiveDashboardAsync(ScopeFilter(filter), ct));

    [HttpGet("operations")]
    [Authorize(Policy = "OperationsDashboardAccess")]
    public async Task<IActionResult> Operations([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Ok(await _bi.GetOperationsDashboardAsync(ScopeFilter(filter), ct));

    [HttpGet("finance")]
    [Authorize(Policy = "FinanceDashboardAccess")]
    public async Task<IActionResult> Finance([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Ok(await _bi.GetFinanceDashboardAsync(ScopeFilter(filter), ct));

    [HttpGet("vendors")]
    [Authorize(Policy = "VendorDashboardAccess")]
    public async Task<IActionResult> Vendors([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Ok(await _bi.GetVendorDashboardAsync(ScopeFilter(filter), ct));

    [HttpGet("export/shipments.csv")]
    [Authorize(Policy = "OperationsDashboardAccess")]
    public async Task<IActionResult> ExportShipmentsCsv([FromQuery] DashboardFilter filter, CancellationToken ct)
    {
        var csv = await _bi.ExportShipmentsCsvAsync(ScopeFilter(filter), ct);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"shipments-report-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
