using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Procurement;

namespace ShipmentERP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ProcurementAccess")]
public class ProcurementController : ControllerBase
{
    private readonly ProcurementService _procurement;
    public ProcurementController(ProcurementService procurement) => _procurement = procurement;

    [HttpGet("vendors")]
    public async Task<IActionResult> GetVendors(CancellationToken ct) => Ok(await _procurement.GetVendorsAsync(ct));

    [HttpPost("vendors")]
    public async Task<IActionResult> CreateVendor([FromBody] CreateVendorRequest req, CancellationToken ct) =>
        Ok(await _procurement.CreateVendorAsync(req, ct));

    [HttpGet("purchase-requests")]
    public async Task<IActionResult> GetPurchaseRequests(CancellationToken ct) => Ok(await _procurement.GetPurchaseRequestsAsync(ct));

    [HttpPost("purchase-requests")]
    public async Task<IActionResult> CreatePurchaseRequest([FromBody] CreatePurchaseRequestDto req, CancellationToken ct) =>
        Ok(await _procurement.CreatePurchaseRequestAsync(req, ct));

    [HttpGet("purchase-orders")]
    public async Task<IActionResult> GetPurchaseOrders(CancellationToken ct) => Ok(await _procurement.GetPurchaseOrdersAsync(ct));

    [HttpPost("purchase-orders")]
    public async Task<IActionResult> CreatePurchaseOrder([FromBody] CreatePurchaseOrderDto req, CancellationToken ct) =>
        Ok(await _procurement.CreatePurchaseOrderAsync(req, ct));

    [HttpPost("purchase-orders/{id:int}/submit")]
    public async Task<IActionResult> SubmitPurchaseOrder(int id, CancellationToken ct) =>
        Ok(await _procurement.SubmitPurchaseOrderForApprovalAsync(id, ct));

    [HttpGet("vendor-contracts")]
    public async Task<IActionResult> GetVendorContracts(CancellationToken ct) =>
        Ok(await _procurement.GetVendorContractsAsync(ct));

    [HttpPost("vendor-contracts")]
    public async Task<IActionResult> CreateVendorContract([FromBody] CreateVendorContractRequest req, CancellationToken ct) =>
        Ok(await _procurement.CreateVendorContractAsync(req, ct));

    [HttpGet("vendor-invoices")]
    public async Task<IActionResult> GetVendorInvoices(CancellationToken ct) =>
        Ok(await _procurement.GetVendorInvoicesAsync(ct));

    [HttpPost("vendor-invoices")]
    public async Task<IActionResult> CreateVendorInvoice([FromBody] CreateVendorInvoiceDto req, CancellationToken ct) =>
        Ok(await _procurement.CreateVendorInvoiceAsync(req, ct));
}
