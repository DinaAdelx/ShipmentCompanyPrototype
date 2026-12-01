using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Finance;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "FinanceAccess")]
public class FinanceController : ControllerBase
{
    private readonly FinanceService _finance;
    public FinanceController(FinanceService finance) => _finance = finance;

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken ct) => Ok(await _finance.GetCustomerInvoicesAsync(ct));

    [HttpPost("invoices/generate")]
    public async Task<IActionResult> GenerateInvoice([FromBody] GenerateCustomerInvoiceRequest req, CancellationToken ct) =>
        Ok(await _finance.GenerateCustomerInvoiceAsync(req, ct));

    [HttpPost("payments")]
    public async Task<IActionResult> RecordPayment([FromBody] RecordCustomerPaymentRequest req, CancellationToken ct) =>
        Ok(await _finance.RecordCustomerPaymentAsync(req, ct));

    [HttpGet("vendor-invoices")]
    public async Task<IActionResult> GetVendorInvoices(CancellationToken ct) =>
        Ok(await _finance.GetVendorInvoicesAsync(ct));

    [HttpPost("vendor-payments")]
    public async Task<IActionResult> RecordVendorPayment([FromBody] RecordVendorPaymentRequest req, CancellationToken ct) =>
        Ok(await _finance.RecordVendorPaymentAsync(req, ct));

    [HttpGet("expenses")]
    public async Task<IActionResult> GetExpenses(CancellationToken ct) => Ok(await _finance.GetExpensesAsync(ct));

    [HttpPost("expenses")]
    public async Task<IActionResult> RecordExpense([FromBody] RecordExpenseRequest req, CancellationToken ct) =>
        Ok(await _finance.RecordExpenseAsync(req, ct));

    [HttpGet("profitability/{shipmentId:int}")]
    public async Task<IActionResult> GetProfitability(int shipmentId, CancellationToken ct) =>
        Ok(await _finance.GetShipmentProfitabilityAsync(shipmentId, ct));
}
