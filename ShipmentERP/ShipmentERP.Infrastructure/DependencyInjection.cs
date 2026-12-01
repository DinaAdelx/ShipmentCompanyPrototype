using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Common;
using ShipmentERP.Infrastructure.BackgroundJobs;
using ShipmentERP.Infrastructure.ExternalIntegrations;
using ShipmentERP.Infrastructure.Persistence;
using ShipmentERP.Infrastructure.Security;

namespace ShipmentERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connStr = config.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\mssqllocaldb;Database=ShipmentErpDb;Trusted_Connection=True;MultipleActiveResultSets=true";

        services.AddDbContext<ShipmentErpDbContext>(options =>
            options.UseSqlServer(connStr));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ShipmentErpDbContext>());
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        // Pluggable External Integration Adapters (Part 8 & ERP-15)
        services.AddScoped<ICarrierApiAdapter, SimulatedFedExAdapter>();
        services.AddScoped<ICarrierApiAdapter, SimulatedDhlAdapter>();
        services.AddScoped<IEmailNotificationAdapter, SimulatedEmailAdapter>();
        services.AddScoped<IPaymentGatewayAdapter, SimulatedPaymentGatewayAdapter>();

        services.AddHostedService<OverdueInvoiceMonitorJob>();

        return services;
    }
}
