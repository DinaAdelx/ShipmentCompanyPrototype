using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Auth;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Finance;
using ShipmentERP.Application.HR;
using ShipmentERP.Application.Procurement;
using ShipmentERP.Application.Reporting;
using ShipmentERP.Application.Sales;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Application.Warehouses;

namespace ShipmentERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuditAndNotificationService>();
        services.AddScoped<AuthAndAdminService>();
        services.AddScoped<ApprovalService>();
        services.AddScoped<SalesService>();
        services.AddScoped<ShipmentService>();
        services.AddScoped<WarehouseService>();
        services.AddScoped<ProcurementService>();
        services.AddScoped<FinanceService>();
        services.AddScoped<HrService>();
        services.AddScoped<BiReportingService>();
        return services;
    }
}
