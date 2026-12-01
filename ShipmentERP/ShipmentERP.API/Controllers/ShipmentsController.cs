using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Shipments;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "OperationsAccess")]
public class ShipmentsController : ControllerBase
{
    private readonly ShipmentService _shipments;
    public ShipmentsController(ShipmentService shipments) => _shipments = shipments;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status = null, CancellationToken ct = default) =>
        Ok(await _shipments.GetShipmentsAsync(status, ct));

    [HttpPost("from-order")]
    public async Task<IActionResult> CreateFromOrder([FromBody] CreateShipmentFromOrderRequest req, CancellationToken ct) =>
        Ok(await _shipments.CreateFromSalesOrderAsync(req, ct));

    [HttpPost("{id:int}/warehouse-check")]
    public async Task<IActionResult> CheckWarehouse(int id, CancellationToken ct) =>
        Ok(await _shipments.CheckWarehouseAvailabilityAsync(id, ct));

    [HttpPost("{id:int}/assign")]
    public async Task<IActionResult> Assign(int id, [FromBody] AssignShipmentRequest req, CancellationToken ct) =>
        Ok(await _shipments.AssignCarrierAndDriverAsync(id, req, ct));

    [HttpPost("{id:int}/dispatch")]
    public async Task<IActionResult> Dispatch(int id, [FromBody] DispatchShipmentRequest req, CancellationToken ct) =>
        Ok(await _shipments.DispatchFromWarehouseAsync(id, req, ct));

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateShipmentStatusRequest req, CancellationToken ct) =>
        Ok(await _shipments.UpdateStatusAsync(id, req, ct));
}
