using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Infrastructure.Persistence;

namespace ShipmentERP.Tests;

public class CustomWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", "ShipmentERP_TestSuiteOnly_32CharSecretKey_2026!");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ShipmentErpDbContext>>();
            services.RemoveAll<ShipmentErpDbContext>();

            services.AddDbContext<ShipmentErpDbContext>(options =>
                options.UseSqlite(_connection));

            // Register an extra custom carrier adapter to verify ERP-15 pluggability
            services.AddScoped<ICarrierApiAdapter, TestUpsCarrierAdapter>();
        });
    }

    public async Task InitializeAsync() => await _connection.OpenAsync();
    public new async Task DisposeAsync() => await _connection.DisposeAsync();
}

public class TestUpsCarrierAdapter : ICarrierApiAdapter
{
    public string ProviderCode => "UPS";
    public string ProviderName => "UPS Freight (Test Plugin)";
    public Task<CarrierBookingResult> BookShipmentAsync(CarrierBookingRequest request, CancellationToken ct = default) =>
        Task.FromResult(new CarrierBookingResult(true, ProviderName, $"UPS-{request.TrackingNumber}", "2 days"));
    public Task<CarrierTrackingUpdate> GetTrackingAsync(string externalReference, CancellationToken ct = default) =>
        Task.FromResult(new CarrierTrackingUpdate(externalReference, "InTransit", "Louisville Hub", DateTime.UtcNow));
}

public class ErpAcceptanceTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public ErpAcceptanceTests(CustomWebAppFactory factory) => _factory = factory;

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string username, string password = "Password123!")
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        var token = body.GetProperty("token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14()
    {
        var salesClient = await CreateAuthenticatedClientAsync("sales");
        var managerClient = await CreateAuthenticatedClientAsync("manager");
        var opsClient = await CreateAuthenticatedClientAsync("ops");
        var financeClient = await CreateAuthenticatedClientAsync("finance");

        // ERP-01: Create a customer and shipment request (quotation)
        var custResp = await salesClient.PostAsJsonAsync("/api/sales/customers", new
        {
            companyName = "Quantum Pharma",
            taxId = "US-55501",
            email = "orders@quantumpharma.com",
            phone = "+1-555-0192",
            billingAddress = "100 Bio Way, Boston, MA",
            creditTerms = "Net 30",
            creditLimit = 100000m,
            contractSummary = "Cold Chain Agreement",
            primaryContactName = "Dr. Sara Lee",
            primaryContactEmail = "slee@quantumpharma.com"
        });
        custResp.EnsureSuccessStatusCode();
        var customer = await custResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int customerId = customer.GetProperty("id").GetInt32();

        var quotResp = await salesClient.PostAsJsonAsync("/api/sales/quotations", new
        {
            customerId,
            originCity = "Newark, NJ",
            destinationCity = "Boston, MA",
            cargoDescription = "Medical Refrigerated Units",
            weightKg = 500m,
            quotedAmount = 3200m,
            notes = "Priority handling"
        });
        quotResp.EnsureSuccessStatusCode();
        var quotation = await quotResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int quotationId = quotation.GetProperty("id").GetInt32();
        quotation.GetProperty("customerId").GetInt32().Should().Be(customerId);

        // Submit quotation for approval
        var subResp = await salesClient.PostAsync($"/api/sales/quotations/{quotationId}/submit", null);
        subResp.EnsureSuccessStatusCode();
        var approvalReq = await subResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int approvalId = approvalReq.GetProperty("id").GetInt32();

        // Manager approves quotation
        var approveResp = await managerClient.PostAsJsonAsync($"/api/approvals/{approvalId}/decide", new
        {
            approved = true,
            comments = "Approved for strategic customer"
        });
        approveResp.EnsureSuccessStatusCode();

        // ERP-02: Convert approved quotation to sales order
        var orderResp = await salesClient.PostAsJsonAsync($"/api/sales/quotations/{quotationId}/convert", new
        {
            requestedDeliveryDate = DateTime.UtcNow.AddDays(3)
        });
        orderResp.EnsureSuccessStatusCode();
        var order = await orderResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int salesOrderId = order.GetProperty("id").GetInt32();
        order.GetProperty("totalAmount").GetDecimal().Should().Be(3200m);

        // ERP-03: Create shipment from sales order
        var shipResp = await opsClient.PostAsJsonAsync("/api/shipments/from-order", new
        {
            salesOrderId,
            warehouseId = 1,
            requiresExternalCarrier = true,
            scheduledPickupDate = DateTime.UtcNow.AddHours(4),
            estimatedDeliveryDate = DateTime.UtcNow.AddDays(3)
        });
        shipResp.EnsureSuccessStatusCode();
        var shipment = await shipResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int shipmentId = shipment.GetProperty("id").GetInt32();
        shipment.GetProperty("status").GetInt32().Should().Be((int)ShipmentStatus.Created);

        // Warehouse availability check
        var whCheck = await opsClient.PostAsync($"/api/shipments/{shipmentId}/warehouse-check", null);
        whCheck.EnsureSuccessStatusCode();

        // ERP-04: Assign carrier and driver
        var assignResp = await opsClient.PostAsJsonAsync($"/api/shipments/{shipmentId}/assign", new
        {
            driverId = 2,
            vendorId = 1,
            externalCarrierCode = "FEDEX",
            assignmentNotes = "Assigned driver + FedEx linehaul"
        });
        assignResp.EnsureSuccessStatusCode();
        var assignedShip = await assignResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        assignedShip.GetProperty("externalCarrierRef").GetString().Should().StartWith("FDX-");

        // ERP-05: Dispatch shipment from warehouse (records InventoryMovement)
        var dispatchResp = await opsClient.PostAsJsonAsync($"/api/shipments/{shipmentId}/dispatch", new
        {
            inventoryItemId = 1,
            quantityUsed = 5,
            location = "Newark Hub (WH-EWR)",
            notes = "Loaded 5 pallets"
        });
        dispatchResp.EnsureSuccessStatusCode();

        // ERP-06: Update shipment status (InTransit)
        var transitResp = await opsClient.PostAsJsonAsync($"/api/shipments/{shipmentId}/status", new
        {
            nextStatus = (int)ShipmentStatus.InTransit,
            location = "Hartford, CT",
            notes = "Passed CT checkpoint"
        });
        transitResp.EnsureSuccessStatusCode();

        // ERP-07: Complete delivery
        var deliverResp = await opsClient.PostAsJsonAsync($"/api/shipments/{shipmentId}/status", new
        {
            nextStatus = (int)ShipmentStatus.Delivered,
            location = "Boston, MA",
            notes = "Signed by Dr. Sara Lee"
        });
        deliverResp.EnsureSuccessStatusCode();
        var deliveredShip = await deliverResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        deliveredShip.GetProperty("status").GetInt32().Should().Be((int)ShipmentStatus.Delivered);
        deliveredShip.GetProperty("deliveryConfirmationNote").GetString().Should().Be("Signed by Dr. Sara Lee");

        // ERP-08: Generate customer invoice
        var invResp = await financeClient.PostAsJsonAsync("/api/finance/invoices/generate", new
        {
            shipmentId,
            taxRatePercent = 8.0m
        });
        invResp.EnsureSuccessStatusCode();
        var invoice = await invResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        invoice.GetProperty("customerId").GetInt32().Should().Be(customerId);
        invoice.GetProperty("shipmentId").GetInt32().Should().Be(shipmentId);
        invoice.GetProperty("subTotal").GetDecimal().Should().Be(3200m);

        // ERP-09: Record vendor expense
        var expResp = await financeClient.PostAsJsonAsync("/api/finance/expenses", new
        {
            shipmentId,
            vendorId = 1,
            category = "CarrierCost",
            description = "FedEx linehaul invoice",
            amount = 1100m
        });
        expResp.EnsureSuccessStatusCode();

        // ERP-10: Calculate shipment profitability
        var profResp = await financeClient.GetAsync($"/api/finance/profitability/{shipmentId}");
        profResp.EnsureSuccessStatusCode();
        var prof = await profResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        prof.GetProperty("revenue").GetDecimal().Should().Be(3200m);
        prof.GetProperty("totalExpenses").GetDecimal().Should().Be(1100m);
        prof.GetProperty("profit").GetDecimal().Should().Be(2100m);

        // ERP-14: Generate management dashboard -> aggregated data matches source records
        var biResp = await managerClient.GetAsync("/api/reports/executive");
        biResp.EnsureSuccessStatusCode();
        var bi = await biResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        bi.GetProperty("totalShipments").GetInt32().Should().BeGreaterThanOrEqualTo(3);
        bi.GetProperty("deliveredShipments").GetInt32().Should().BeGreaterThanOrEqualTo(2);
        bi.GetProperty("totalRevenue").GetDecimal().Should().BeGreaterThanOrEqualTo(8000m); // 4800 seed + 3200 new
    }

    [Fact]
    public async Task ERP11_UnauthorizedDepartment_AccessesRestrictedData_IsDenied()
    {
        var warehouseClient = await CreateAuthenticatedClientAsync("warehouse");
        var resp = await warehouseClient.GetAsync("/api/finance/invoices");
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var salesClient = await CreateAuthenticatedClientAsync("sales");
        var adminResp = await salesClient.GetAsync("/api/admin/users");
        adminResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ERP12_ApprovalRejected_BlocksOrderConversion()
    {
        var salesClient = await CreateAuthenticatedClientAsync("sales");
        var managerClient = await CreateAuthenticatedClientAsync("manager");

        var quotResp = await salesClient.PostAsJsonAsync("/api/sales/quotations", new
        {
            customerId = 1,
            originCity = "Newark, NJ",
            destinationCity = "Miami, FL",
            cargoDescription = "Test Rejection Cargo",
            weightKg = 200m,
            quotedAmount = 1500m,
            notes = "Test"
        });
        var quotationId = (await quotResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts)).GetProperty("id").GetInt32();

        var subResp = await salesClient.PostAsync($"/api/sales/quotations/{quotationId}/submit", null);
        var approvalId = (await subResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts)).GetProperty("id").GetInt32();

        var rejectResp = await managerClient.PostAsJsonAsync($"/api/approvals/{approvalId}/decide", new
        {
            approved = false,
            comments = "Margin too low"
        });
        rejectResp.EnsureSuccessStatusCode();

        var convertResp = await salesClient.PostAsJsonAsync($"/api/sales/quotations/{quotationId}/convert", new
        {
            requestedDeliveryDate = DateTime.UtcNow.AddDays(5)
        });
        convertResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ERP13_VendorDeliveryDelayed_VisibleInOperationsAndManagement()
    {
        var opsClient = await CreateAuthenticatedClientAsync("ops");
        var managerClient = await CreateAuthenticatedClientAsync("manager");

        // Shipment 2 from seed is InTransit -> transition to Delayed
        var delayResp = await opsClient.PostAsJsonAsync("/api/shipments/2/status", new
        {
            nextStatus = (int)ShipmentStatus.Delayed,
            location = "Toledo, OH",
            notes = "Severe winter storm delay"
        });
        delayResp.EnsureSuccessStatusCode();

        var execBi = await managerClient.GetFromJsonAsync<JsonElement>("/api/reports/executive", JsonOpts);
        execBi.GetProperty("delayedShipments").GetInt32().Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task ERP15_AddNewShipmentProviderAdapter_WorksWithoutChangingWorkflow()
    {
        var opsClient = await CreateAuthenticatedClientAsync("ops");
        var salesClient = await CreateAuthenticatedClientAsync("sales");
        var managerClient = await CreateAuthenticatedClientAsync("manager");

        // Create quick approved order -> shipment
        var q = await (await salesClient.PostAsJsonAsync("/api/sales/quotations", new
        {
            customerId = 1,
            originCity = "Newark, NJ",
            destinationCity = "Seattle, WA",
            cargoDescription = "Plugin Adapter Test",
            weightKg = 100m,
            quotedAmount = 1200m
        })).Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int qId = q.GetProperty("id").GetInt32();

        var app = await (await salesClient.PostAsync($"/api/sales/quotations/{qId}/submit", null))
            .Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        await managerClient.PostAsJsonAsync($"/api/approvals/{app.GetProperty("id").GetInt32()}/decide", new { approved = true, comments = "OK" });
        var so = await (await salesClient.PostAsJsonAsync($"/api/sales/quotations/{qId}/convert", new { requestedDeliveryDate = DateTime.UtcNow.AddDays(4) }))
            .Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        var sh = await (await opsClient.PostAsJsonAsync("/api/shipments/from-order", new { salesOrderId = so.GetProperty("id").GetInt32(), warehouseId = 1, requiresExternalCarrier = true }))
            .Content.ReadFromJsonAsync<JsonElement>(JsonOpts);

        // Assign using the newly registered UPS test adapter ("UPS")
        var assignResp = await opsClient.PostAsJsonAsync($"/api/shipments/{sh.GetProperty("id").GetInt32()}/assign", new
        {
            externalCarrierCode = "UPS",
            assignmentNotes = "Using new UPS adapter"
        });
        assignResp.EnsureSuccessStatusCode();
        var updated = await assignResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        updated.GetProperty("externalCarrierName").GetString().Should().Be("UPS Freight (Test Plugin)");
        updated.GetProperty("externalCarrierRef").GetString().Should().StartWith("UPS-");
    }

    [Fact]
    public async Task BI_Dashboard_Filters_And_SourceRecord_Consistency()
    {
        var managerClient = await CreateAuthenticatedClientAsync("manager");

        var filteredExec = await managerClient.GetFromJsonAsync<JsonElement>("/api/reports/executive?destination=San%20Jose", JsonOpts);
        filteredExec.GetProperty("totalShipments").GetInt32().Should().Be(1);
        filteredExec.GetProperty("deliveredShipments").GetInt32().Should().Be(1);
        filteredExec.GetProperty("totalRevenue").GetDecimal().Should().Be(4800m);
        filteredExec.GetProperty("totalExpenses").GetDecimal().Should().Be(2200m);
        filteredExec.GetProperty("estimatedProfit").GetDecimal().Should().Be(2600m);

        var opsFiltered = await managerClient.GetFromJsonAsync<JsonElement>("/api/reports/operations?status=Delivered", JsonOpts);
        opsFiltered.GetProperty("shipmentsByStatus").GetArrayLength().Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task DepartmentAccessControl_EnforcesStrictRoleAndDataBoundaries()
    {
        var salesClient = await CreateAuthenticatedClientAsync("sales");
        var opsClient = await CreateAuthenticatedClientAsync("ops");
        var warehouseClient = await CreateAuthenticatedClientAsync("warehouse");
        var procurementClient = await CreateAuthenticatedClientAsync("procurement");
        var financeClient = await CreateAuthenticatedClientAsync("finance");
        var hrClient = await CreateAuthenticatedClientAsync("hr");

        // Reports & Exports must be strictly restricted by role
        (await warehouseClient.GetAsync("/api/reports/executive")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await warehouseClient.GetAsync("/api/reports/operations")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await warehouseClient.GetAsync("/api/reports/finance")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await warehouseClient.GetAsync("/api/reports/vendors")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await warehouseClient.GetAsync("/api/reports/export/shipments.csv")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await salesClient.GetAsync("/api/reports/finance")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await salesClient.GetAsync("/api/reports/executive")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await opsClient.GetAsync("/api/reports/finance")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await financeClient.GetAsync("/api/reports/operations")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await procurementClient.GetAsync("/api/reports/finance")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Authorized BI endpoints succeed
        (await opsClient.GetAsync("/api/reports/operations")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await financeClient.GetAsync("/api/reports/finance")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await procurementClient.GetAsync("/api/reports/vendors")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Cross-department endpoints denied
        (await hrClient.GetAsync("/api/sales/customers")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await hrClient.GetAsync("/api/approvals")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await warehouseClient.GetAsync("/api/approvals")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await procurementClient.GetAsync("/api/hr/employees")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Department data isolation: Sales user only sees their own department in /api/admin/departments
        var salesDepts = await salesClient.GetFromJsonAsync<JsonElement[]>("/api/admin/departments", JsonOpts);
        salesDepts.Should().NotBeNull();
        salesDepts!.Should().HaveCount(1);
        salesDepts![0].GetProperty("code").GetString().Should().Be("SALES");

        // Unauthenticated requests must be rejected with 401 Unauthorized
        var anonClient = _factory.CreateClient();
        (await anonClient.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonClient.GetAsync("/api/sales/customers")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonClient.GetAsync("/api/shipments")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonClient.GetAsync("/api/reports/executive")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonClient.GetAsync("/api/admin/departments")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SignalR_DepartmentNotifications_AreIsolatedToTargetDepartment()
    {
        async Task<string> GetTokenAsync(string username)
        {
            var c = _factory.CreateClient();
            var r = await c.PostAsJsonAsync("/api/auth/login", new { username, password = "Password123!" });
            r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<JsonElement>(JsonOpts)).GetProperty("token").GetString()!;
        }

        var managerToken = await GetTokenAsync("manager");
        var warehouseToken = await GetTokenAsync("warehouse");

        var managerEvents = new List<string>();
        var warehouseEvents = new List<string>();

        await using var managerHub = new HubConnectionBuilder()
            .WithUrl("http://localhost/hubs/notifications", o =>
            {
                o.AccessTokenProvider = () => Task.FromResult<string?>(managerToken);
                o.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        await using var warehouseHub = new HubConnectionBuilder()
            .WithUrl("http://localhost/hubs/notifications", o =>
            {
                o.AccessTokenProvider = () => Task.FromResult<string?>(warehouseToken);
                o.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        managerHub.On<JsonElement>("NotificationReceived", e => managerEvents.Add(e.GetProperty("title").GetString() ?? ""));
        warehouseHub.On<JsonElement>("NotificationReceived", e => warehouseEvents.Add(e.GetProperty("title").GetString() ?? ""));

        await managerHub.StartAsync();
        await warehouseHub.StartAsync();

        // Sales submits quotation -> sends ApprovalRequired notification ONLY to Management (MGMT)
        var salesClient = await CreateAuthenticatedClientAsync("sales");
        var q = await (await salesClient.PostAsJsonAsync("/api/sales/quotations", new
        {
            customerId = 1,
            originCity = "Newark, NJ",
            destinationCity = "Atlanta, GA",
            cargoDescription = "SignalR Isolation Cargo",
            weightKg = 300m,
            quotedAmount = 1900m
        })).Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        int qId = q.GetProperty("id").GetInt32();
        (await salesClient.PostAsync($"/api/sales/quotations/{qId}/submit", null)).EnsureSuccessStatusCode();

        await Task.Delay(300);

        managerEvents.Should().Contain(t => t.Contains("Approval Required"));
        warehouseEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Notification_TargetUserId_IsIsolatedToTargetUser()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShipmentErpDbContext>();
        var salesUser = await db.Users.FirstAsync(u => u.Username == "sales");
        var opsUser = await db.Users.FirstAsync(u => u.Username == "ops");

        var privNotif = new Domain.Entities.Notification
        {
            TargetUserId = salesUser.Id,
            TargetDepartmentId = salesUser.DepartmentId,
            Title = "Private Sales Bonus Alert",
            Message = "Confidential to Marcus Chen"
        };
        db.Notifications.Add(privNotif);
        await db.SaveChangesAsync();

        var opsClient = await CreateAuthenticatedClientAsync("ops");
        var managerClient = await CreateAuthenticatedClientAsync("manager");
        var salesClient = await CreateAuthenticatedClientAsync("sales");

        // Ops and Manager must NOT see or modify another user's private notification
        var opsNotifs = await opsClient.GetFromJsonAsync<JsonElement[]>("/api/admin/notifications", JsonOpts);
        opsNotifs!.Any(n => n.GetProperty("id").GetInt32() == privNotif.Id).Should().BeFalse();

        var mgrNotifs = await managerClient.GetFromJsonAsync<JsonElement[]>("/api/admin/notifications", JsonOpts);
        mgrNotifs!.Any(n => n.GetProperty("id").GetInt32() == privNotif.Id).Should().BeFalse();

        (await opsClient.PostAsync($"/api/admin/notifications/{privNotif.Id}/read", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Target user CAN see and mark it read
        var salesNotifs = await salesClient.GetFromJsonAsync<JsonElement[]>("/api/admin/notifications", JsonOpts);
        salesNotifs!.Any(n => n.GetProperty("id").GetInt32() == privNotif.Id).Should().BeTrue();
        (await salesClient.PostAsync($"/api/admin/notifications/{privNotif.Id}/read", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Warehouse_NegativeOrZeroQuantity_IsRejected()
    {
        var whClient = await CreateAuthenticatedClientAsync("warehouse");

        var zeroResp = await whClient.PostAsJsonAsync("/api/warehouse/movements", new
        {
            inventoryItemId = 1,
            movementType = 1,
            quantity = 0,
            referenceNumber = "TEST-ZERO",
            notes = "Invalid zero"
        });
        zeroResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var negResp = await whClient.PostAsJsonAsync("/api/warehouse/movements", new
        {
            inventoryItemId = 1,
            movementType = 1,
            quantity = -5,
            referenceNumber = "TEST-NEG",
            notes = "Invalid negative"
        });
        negResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Finance_Overpayment_IsRejected()
    {
        var financeClient = await CreateAuthenticatedClientAsync("finance");

        // Seeded INV-2026-0001 is already Paid; attempting payment or overpayment must return 400 BadRequest
        var overpayResp = await financeClient.PostAsJsonAsync("/api/finance/payments", new
        {
            customerInvoiceId = 1,
            amount = 99999m,
            method = 0,
            notes = "Overpayment attempt"
        });
        overpayResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
