using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Infrastructure.Persistence;

namespace ShipmentERP.Infrastructure.BackgroundJobs;

public class OverdueInvoiceMonitorJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueInvoiceMonitorJob> _logger;

    public OverdueInvoiceMonitorJob(IServiceScopeFactory scopeFactory, ILogger<OverdueInvoiceMonitorJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ShipmentErpDbContext>();
                var now = DateTime.UtcNow;

                var overdueInvoices = await db.CustomerInvoices
                    .Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid) && i.DueDate < now)
                    .ToListAsync(stoppingToken);

                if (overdueInvoices.Count > 0)
                {
                    foreach (var inv in overdueInvoices)
                        inv.Status = InvoiceStatus.Overdue;

                    await db.SaveChangesAsync(stoppingToken);
                    _logger.LogInformation("Marked {Count} customer invoices as Overdue.", overdueInvoices.Count);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "OverdueInvoiceMonitorJob iteration failed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }
}
