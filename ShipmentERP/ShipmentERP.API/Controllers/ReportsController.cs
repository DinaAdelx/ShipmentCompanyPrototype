using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Reporting;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly BiReportingService _bi;
    public ReportsController(BiReportingService bi) => _bi = bi;

    [HttpGet("executive")]
    public async Task<IActionResult> Executive(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int? customerId,
        [FromQuery] int? vendorId,
        [FromQuery] ShipmentStatus? status,
        [FromQuery] string? destination,
        CancellationToken ct) =>
        Ok(await _bi.GetExecutiveDashboardAsync(new DashboardFilter(fromDate, toDate, customerId, vendorId, status, destination), ct));

    [HttpGet("operations")]
    public async Task<IActionResult> Operations(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int? customerId,
        [FromQuery] int? vendorId,
        [FromQuery] ShipmentStatus? status,
        [FromQuery] string? destination,
        CancellationToken ct) =>
        Ok(await _bi.GetOperationsDashboardAsync(new DashboardFilter(fromDate, toDate, customerId, vendorId, status, destination), ct));

    [HttpGet("finance")]
    public async Task<IActionResult> Finance(CancellationToken ct) => Ok(await _bi.GetFinanceDashboardAsync(ct));

    [HttpGet("vendors")]
    public async Task<IActionResult> Vendors(CancellationToken ct) => Ok(await _bi.GetVendorDashboardAsync(ct));

    [HttpGet("export/shipments.csv")]
    public async Task<IActionResult> ExportShipmentsCsv(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] ShipmentStatus? status,
        [FromQuery] string? destination,
        CancellationToken ct)
    {
        var csv = await _bi.ExportShipmentsCsvAsync(new DashboardFilter(fromDate, toDate, null, null, status, destination), ct);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"shipments-report-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
