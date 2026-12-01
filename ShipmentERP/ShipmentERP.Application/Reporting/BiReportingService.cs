using System.Text;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Reporting;

public record DashboardFilter(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int? CustomerId = null,
    int? VendorId = null,
    ShipmentStatus? Status = null,
    string? Destination = null);

public class BiReportingService
{
    private readonly IApplicationDbContext _db;

    public BiReportingService(IApplicationDbContext db) => _db = db;

    public async Task<object> GetExecutiveDashboardAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var shipmentsQuery = ApplyShipmentFilters(_db.Shipments.AsQueryable(), filter);

        var totalShipments = await shipmentsQuery.CountAsync(ct);
        var inProgress = await shipmentsQuery.CountAsync(s =>
            s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled, ct);
        var delivered = await shipmentsQuery.CountAsync(s => s.Status == ShipmentStatus.Delivered, ct);
        var delayed = await shipmentsQuery.CountAsync(s =>
            s.Status == ShipmentStatus.Delayed || s.Status == ShipmentStatus.Exception, ct);

        var invoiceQuery = _db.CustomerInvoices.Where(i => i.Status != InvoiceStatus.Cancelled);
        if (filter.FromDate.HasValue) invoiceQuery = invoiceQuery.Where(i => i.IssuedDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) invoiceQuery = invoiceQuery.Where(i => i.IssuedDate <= filter.ToDate.Value);
        if (filter.CustomerId.HasValue) invoiceQuery = invoiceQuery.Where(i => i.CustomerId == filter.CustomerId.Value);

        var invoiceAmounts = await invoiceQuery
            .Select(i => new { i.SubTotal, i.TotalAmount, i.PaidAmount, i.Status })
            .ToListAsync(ct);

        var totalRevenue = invoiceAmounts.Sum(i => i.SubTotal);
        var outstandingReceivables = invoiceAmounts
            .Where(i => i.Status != InvoiceStatus.Paid)
            .Sum(i => i.TotalAmount - i.PaidAmount);

        var expenseQuery = _db.Expenses.AsQueryable();
        if (filter.FromDate.HasValue) expenseQuery = expenseQuery.Where(e => e.ExpenseDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) expenseQuery = expenseQuery.Where(e => e.ExpenseDate <= filter.ToDate.Value);
        if (filter.VendorId.HasValue) expenseQuery = expenseQuery.Where(e => e.VendorId == filter.VendorId.Value);

        var expenseAmounts = await expenseQuery.Select(e => e.Amount).ToListAsync(ct);
        var totalExpenses = expenseAmounts.Sum();

        return new
        {
            TotalShipments = totalShipments,
            ShipmentsInProgress = inProgress,
            DeliveredShipments = delivered,
            DelayedShipments = delayed,
            TotalRevenue = totalRevenue,
            TotalExpenses = totalExpenses,
            EstimatedProfit = totalRevenue - totalExpenses,
            OutstandingCustomerInvoices = outstandingReceivables
        };
    }

    public async Task<object> GetOperationsDashboardAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var shipmentsQuery = ApplyShipmentFilters(_db.Shipments.AsQueryable(), filter);

        var byStatus = await shipmentsQuery
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(ct);

        var deliveredList = await shipmentsQuery
            .Where(s => s.DispatchedAt.HasValue && s.ActualDeliveryDate.HasValue)
            .Select(s => new { s.DispatchedAt, s.ActualDeliveryDate })
            .ToListAsync(ct);

        var avgDeliveryHours = deliveredList.Count > 0
            ? Math.Round(deliveredList.Average(d => (d.ActualDeliveryDate!.Value - d.DispatchedAt!.Value).TotalHours), 1)
            : 0.0;

        var delayedByCarrier = await _db.ShipmentAssignments
            .Include(a => a.Shipment)
            .Include(a => a.Vendor)
            .Where(a => a.VendorId != null && (a.Shipment.Status == ShipmentStatus.Delayed || a.Shipment.Status == ShipmentStatus.Exception))
            .GroupBy(a => a.Vendor!.Name)
            .Select(g => new { Carrier = g.Key, DelayedCount = g.Count() })
            .ToListAsync(ct);

        var destRows = await shipmentsQuery
            .Select(s => new { s.DestinationCity, s.WeightKg })
            .ToListAsync(ct);

        var volumeByDestination = destRows
            .GroupBy(s => s.DestinationCity)
            .Select(g => new { Destination = g.Key, Count = g.Count(), TotalWeightKg = g.Sum(x => x.WeightKg) })
            .OrderByDescending(x => x.Count)
            .ToList();

        var warehouseUtilization = await _db.Warehouses
            .Select(w => new
            {
                w.Code,
                w.Name,
                w.CapacityUnits,
                w.UsedUnits,
                UtilizationPercent = w.CapacityUnits > 0 ? Math.Round((decimal)w.UsedUnits / w.CapacityUnits * 100m, 1) : 0m
            })
            .ToListAsync(ct);

        return new
        {
            ShipmentsByStatus = byStatus,
            AverageDeliveryHours = avgDeliveryHours,
            DelayedByCarrier = delayedByCarrier,
            VolumeByDestination = volumeByDestination,
            WarehouseUtilization = warehouseUtilization
        };
    }

    public async Task<object> GetFinanceDashboardAsync(CancellationToken ct = default)
    {
        var invoices = await _db.CustomerInvoices.Include(i => i.Customer)
            .Where(i => i.Status != InvoiceStatus.Cancelled)
            .ToListAsync(ct);

        var expenses = await _db.Expenses.ToListAsync(ct);

        var revenueByMonth = invoices
            .GroupBy(i => i.IssuedDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new { Month = g.Key, Amount = g.Sum(x => x.SubTotal) });

        var expensesByMonth = expenses
            .GroupBy(e => e.ExpenseDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new { Month = g.Key, Amount = g.Sum(x => x.Amount) });

        var revenueByCustomer = invoices
            .GroupBy(i => i.Customer.CompanyName)
            .Select(g => new { Customer = g.Key, Revenue = g.Sum(x => x.SubTotal) })
            .OrderByDescending(x => x.Revenue);

        var outstandingReceivables = invoices
            .Where(i => i.Status != InvoiceStatus.Paid)
            .Sum(i => i.TotalAmount - i.PaidAmount);

        var payableBalances = await _db.VendorInvoices
            .Where(v => v.Status != InvoiceStatus.Paid && v.Status != InvoiceStatus.Cancelled)
            .Select(v => v.Amount - v.PaidAmount)
            .ToListAsync(ct);
        var outstandingPayables = payableBalances.Sum();

        var totalRevenue = invoices.Sum(i => i.SubTotal);
        var totalExpenses = expenses.Sum(e => e.Amount);

        return new
        {
            RevenueByMonth = revenueByMonth,
            ExpensesByMonth = expensesByMonth,
            TotalRevenue = totalRevenue,
            TotalExpenses = totalExpenses,
            NetProfit = totalRevenue - totalExpenses,
            OutstandingReceivables = outstandingReceivables,
            OutstandingVendorPayables = outstandingPayables,
            RevenueByCustomer = revenueByCustomer
        };
    }

    public async Task<object> GetVendorDashboardAsync(CancellationToken ct = default)
    {
        var vendors = await _db.Vendors.ToListAsync(ct);
        var assignments = await _db.ShipmentAssignments.Include(a => a.Shipment).Where(a => a.VendorId != null).ToListAsync(ct);
        var expenses = await _db.Expenses.Where(e => e.VendorId != null).ToListAsync(ct);

        return vendors.Select(v =>
        {
            var vAssign = assignments.Where(a => a.VendorId == v.Id).ToList();
            var totalShipments = vAssign.Count;
            var lateOrException = vAssign.Count(a => a.Shipment.Status is ShipmentStatus.Delayed or ShipmentStatus.Exception);
            var cost = expenses.Where(e => e.VendorId == v.Id).Sum(e => e.Amount);

            return new
            {
                v.Id,
                v.VendorCode,
                v.Name,
                ShipmentsCount = totalShipments,
                LateDeliveries = lateOrException,
                TotalCost = cost,
                v.PerformanceScore
            };
        }).ToList();
    }

    public async Task<string> ExportShipmentsCsvAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var list = await ApplyShipmentFilters(_db.Shipments.Include(s => s.Customer), filter)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("TrackingNumber,Customer,Origin,Destination,WeightKg,Status,ExternalCarrier,CreatedAt");
        foreach (var s in list)
        {
            sb.AppendLine($"\"{s.TrackingNumber}\",\"{s.Customer.CompanyName}\",\"{s.OriginCity}\",\"{s.DestinationCity}\",{s.WeightKg},\"{s.Status}\",\"{s.ExternalCarrierName ?? "Internal Fleet"}\",\"{s.CreatedAt:yyyy-MM-dd}\"");
        }
        return sb.ToString();
    }

    private static IQueryable<Domain.Entities.Shipment> ApplyShipmentFilters(
        IQueryable<Domain.Entities.Shipment> query, DashboardFilter filter)
    {
        if (filter.FromDate.HasValue) query = query.Where(s => s.CreatedAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(s => s.CreatedAt <= filter.ToDate.Value);
        if (filter.CustomerId.HasValue) query = query.Where(s => s.CustomerId == filter.CustomerId.Value);
        if (filter.Status.HasValue) query = query.Where(s => s.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Destination))
            query = query.Where(s => s.DestinationCity.Contains(filter.Destination));
        if (filter.VendorId.HasValue)
            query = query.Where(s => s.Assignments.Any(a => a.VendorId == filter.VendorId.Value));
        return query;
    }
}
