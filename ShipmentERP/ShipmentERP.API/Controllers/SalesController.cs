using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Sales;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SalesAccess")]
public class SalesController : ControllerBase
{
    private readonly SalesService _sales;
    public SalesController(SalesService sales) => _sales = sales;

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct) => Ok(await _sales.GetCustomersAsync(ct));

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest req, CancellationToken ct) =>
        Ok(await _sales.CreateCustomerAsync(req, ct));

    [HttpPost("customers/{id:int}/communications")]
    public async Task<IActionResult> LogCommunication(int id, [FromBody] LogCommunicationRequest req, CancellationToken ct) =>
        Ok(await _sales.LogCommunicationAsync(id, req, ct));

    [HttpGet("quotations")]
    public async Task<IActionResult> GetQuotations(CancellationToken ct) => Ok(await _sales.GetQuotationsAsync(ct));

    [HttpPost("quotations")]
    public async Task<IActionResult> CreateQuotation([FromBody] CreateQuotationRequest req, CancellationToken ct) =>
        Ok(await _sales.CreateQuotationAsync(req, ct));

    [HttpPost("quotations/{id:int}/submit")]
    public async Task<IActionResult> SubmitQuotation(int id, CancellationToken ct) =>
        Ok(await _sales.SubmitQuotationForApprovalAsync(id, ct));

    [HttpPost("quotations/{id:int}/convert")]
    public async Task<IActionResult> ConvertToOrder(int id, [FromBody] ConvertQuotationToOrderRequest req, CancellationToken ct) =>
        Ok(await _sales.ConvertQuotationToOrderAsync(id, req, ct));

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct) => Ok(await _sales.GetSalesOrdersAsync(ct));
}
