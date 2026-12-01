using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Warehouses;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "WarehouseAccess")]
public class WarehouseController : ControllerBase
{
    private readonly WarehouseService _warehouse;
    public WarehouseController(WarehouseService warehouse) => _warehouse = warehouse;

    [HttpGet("warehouses")]
    public async Task<IActionResult> GetWarehouses(CancellationToken ct) => Ok(await _warehouse.GetWarehousesAsync(ct));

    [HttpGet("inventory")]
    public async Task<IActionResult> GetInventory(CancellationToken ct) => Ok(await _warehouse.GetInventoryItemsAsync(ct));

    [HttpPost("inventory")]
    public async Task<IActionResult> CreateInventoryItem([FromBody] CreateInventoryItemRequest req, CancellationToken ct) =>
        Ok(await _warehouse.CreateInventoryItemAsync(req, ct));

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements(CancellationToken ct) => Ok(await _warehouse.GetMovementsAsync(ct));

    [HttpPost("movements")]
    public async Task<IActionResult> RecordMovement([FromBody] RecordInventoryMovementRequest req, CancellationToken ct) =>
        Ok(await _warehouse.RecordMovementAsync(req, ct));
}
