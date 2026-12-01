using System.Text;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Reporting;

public record DashboardFilter(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int? DepartmentId = null,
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

        var invoiceQuery = ApplyInvoiceFilters(_db.CustomerInvoices.AsQueryable(), filter);
        var totalRevenue = (decimal)await invoiceQuery.SumAsync(i => (double)i.SubTotal, ct);
        var outstandingReceivables = (decimal)await invoiceQuery
            .Where(i => i.Status != InvoiceStatus.Paid)
            .SumAsync(i => (double)(i.TotalAmount - i.PaidAmount), ct);

        var expenseQuery = ApplyExpenseFilters(_db.Expenses.AsQueryable(), filter);
        var totalExpenses = (decimal)await expenseQuery.SumAsync(e => (double)e.Amount, ct);

        return new
        {
            TotalShipments = totalShipments,
            ShipmentsInProgress = inProgress,
            DeliveredShipments = delivered,
            DelayedShipments = delayed,
            TotalRevenue = Math.Round(totalRevenue, 2),
            TotalExpenses = Math.Round(totalExpenses, 2),
            EstimatedProfit = Math.Round(totalRevenue - totalExpenses, 2),
            OutstandingCustomerInvoices = Math.Round(outstandingReceivables, 2)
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
            .Where(a => a.VendorId != null
                && (!filter.VendorId.HasValue || a.VendorId == filter.VendorId.Value)
                && (a.Shipment.Status == ShipmentStatus.Delayed || a.Shipment.Status == ShipmentStatus.Exception))
            .GroupBy(a => a.Vendor!.Name)
            .Select(g => new { Carrier = g.Key, DelayedCount = g.Count() })
            .ToListAsync(ct);

        var volumeByDestination = await shipmentsQuery
            .GroupBy(s => s.DestinationCity)
            .Select(g => new
            {
                Destination = g.Key,
                Count = g.Count(),
                TotalWeightKg = Math.Round((decimal)g.Sum(x => (double)x.WeightKg), 2)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync(ct);

        // Warehouse utilization is facility-level capacity and is not filtered by customer/status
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

    public async Task<object> GetFinanceDashboardAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var invoiceQuery = ApplyInvoiceFilters(_db.CustomerInvoices.Include(i => i.Customer), filter);
        var expenseQuery = ApplyExpenseFilters(_db.Expenses.AsQueryable(), filter);

        var totalRevenue = (decimal)await invoiceQuery.SumAsync(i => (double)i.SubTotal, ct);
        var totalExpenses = (decimal)await expenseQuery.SumAsync(e => (double)e.Amount, ct);
        var outstandingReceivables = (decimal)await invoiceQuery
            .Where(i => i.Status != InvoiceStatus.Paid)
            .SumAsync(i => (double)(i.TotalAmount - i.PaidAmount), ct);

        var vendorInvQuery = _db.VendorInvoices.Where(v => v.Status != InvoiceStatus.Paid && v.Status != InvoiceStatus.Cancelled);
        if (filter.VendorId.HasValue) vendorInvQuery = vendorInvQuery.Where(v => v.VendorId == filter.VendorId.Value);
        var outstandingPayables = (decimal)await vendorInvQuery.SumAsync(v => (double)(v.Amount - v.PaidAmount), ct);

        var revenueByMonth = (await invoiceQuery
            .Select(i => new { i.IssuedDate.Year, i.IssuedDate.Month, i.SubTotal })
            .ToListAsync(ct))
            .GroupBy(x => $"{x.Year:D4}-{x.Month:D2}")
            .OrderBy(g => g.Key)
            .Select(g => new { Month = g.Key, Amount = g.Sum(x => x.SubTotal) });

        var expensesByMonth = (await expenseQuery
            .Select(e => new { e.ExpenseDate.Year, e.ExpenseDate.Month, e.Amount })
            .ToListAsync(ct))
            .GroupBy(x => $"{x.Year:D4}-{x.Month:D2}")
            .OrderBy(g => g.Key)
            .Select(g => new { Month = g.Key, Amount = g.Sum(x => x.Amount) });

        var revenueByCustomer = (await invoiceQuery
            .GroupBy(i => i.Customer.CompanyName)
            .Select(g => new { Customer = g.Key, Revenue = Math.Round((decimal)g.Sum(x => (double)x.SubTotal), 2) })
            .ToListAsync(ct))
            .OrderByDescending(x => x.Revenue)
            .ToList();

        return new
        {
            RevenueByMonth = revenueByMonth,
            ExpensesByMonth = expensesByMonth,
            TotalRevenue = Math.Round(totalRevenue, 2),
            TotalExpenses = Math.Round(totalExpenses, 2),
            NetProfit = Math.Round(totalRevenue - totalExpenses, 2),
            OutstandingReceivables = Math.Round(outstandingReceivables, 2),
            OutstandingVendorPayables = Math.Round(outstandingPayables, 2),
            RevenueByCustomer = revenueByCustomer
        };
    }

    public async Task<object> GetVendorDashboardAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var vendorQuery = _db.Vendors.AsQueryable();
        if (filter.VendorId.HasValue) vendorQuery = vendorQuery.Where(v => v.Id == filter.VendorId.Value);

        var assignQuery = _db.ShipmentAssignments.Where(a => a.VendorId != null);
        if (filter.FromDate.HasValue) assignQuery = assignQuery.Where(a => a.Shipment.CreatedAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) assignQuery = assignQuery.Where(a => a.Shipment.CreatedAt <= filter.ToDate.Value);
        if (filter.Status.HasValue) assignQuery = assignQuery.Where(a => a.Shipment.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Destination))
            assignQuery = assignQuery.Where(a => a.Shipment.DestinationCity.Contains(filter.Destination));

        var shipmentCounts = await assignQuery
            .GroupBy(a => a.VendorId!.Value)
            .Select(g => new
            {
                VendorId = g.Key,
                ShipmentsCount = g.Count(),
                LateDeliveries = g.Count(a => a.Shipment.Status == ShipmentStatus.Delayed || a.Shipment.Status == ShipmentStatus.Exception)
            })
            .ToDictionaryAsync(x => x.VendorId, ct);

        var expenseQuery = ApplyExpenseFilters(_db.Expenses.Where(e => e.VendorId != null), filter);
        var vendorCosts = await expenseQuery
            .GroupBy(e => e.VendorId!.Value)
            .Select(g => new { VendorId = g.Key, TotalCost = Math.Round((decimal)g.Sum(x => (double)x.Amount), 2) })
            .ToDictionaryAsync(x => x.VendorId, x => x.TotalCost, ct);

        var vendors = await vendorQuery.Select(v => new { v.Id, v.VendorCode, v.Name, v.PerformanceScore }).ToListAsync(ct);

        return vendors.Select(v =>
        {
            shipmentCounts.TryGetValue(v.Id, out var counts);
            vendorCosts.TryGetValue(v.Id, out var cost);
            return new
            {
                v.Id,
                v.VendorCode,
                v.Name,
                ShipmentsCount = counts?.ShipmentsCount ?? 0,
                LateDeliveries = counts?.LateDeliveries ?? 0,
                TotalCost = cost,
                v.PerformanceScore
            };
        }).ToList();
    }

    public async Task<string> ExportShipmentsCsvAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var list = await ApplyShipmentFilters(_db.Shipments.Include(s => s.Customer), filter)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new
            {
                s.TrackingNumber,
                Customer = s.Customer.CompanyName,
                s.OriginCity,
                s.DestinationCity,
                s.WeightKg,
                s.Status,
                s.ExternalCarrierName,
                s.CreatedAt
            })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("TrackingNumber,Customer,Origin,Destination,WeightKg,Status,ExternalCarrier,CreatedAt");
        foreach (var s in list)
        {
            sb.AppendLine($"\"{s.TrackingNumber}\",\"{s.Customer}\",\"{s.OriginCity}\",\"{s.DestinationCity}\",{s.WeightKg},\"{s.Status}\",\"{s.ExternalCarrierName ?? "Internal Fleet"}\",\"{s.CreatedAt:yyyy-MM-dd}\"");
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

    private static IQueryable<Domain.Entities.CustomerInvoice> ApplyInvoiceFilters(
        IQueryable<Domain.Entities.CustomerInvoice> query, DashboardFilter filter)
    {
        query = query.Where(i => i.Status != InvoiceStatus.Cancelled);
        if (filter.FromDate.HasValue) query = query.Where(i => i.IssuedDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(i => i.IssuedDate <= filter.ToDate.Value);
        if (filter.CustomerId.HasValue) query = query.Where(i => i.CustomerId == filter.CustomerId.Value);
        if (filter.Status.HasValue) query = query.Where(i => i.Shipment.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Destination))
            query = query.Where(i => i.Shipment.DestinationCity.Contains(filter.Destination));
        if (filter.VendorId.HasValue)
            query = query.Where(i => i.Shipment.Assignments.Any(a => a.VendorId == filter.VendorId.Value));
        return query;
    }

    private static IQueryable<Domain.Entities.Expense> ApplyExpenseFilters(
        IQueryable<Domain.Entities.Expense> query, DashboardFilter filter)
    {
        if (filter.FromDate.HasValue) query = query.Where(e => e.ExpenseDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.ExpenseDate <= filter.ToDate.Value);
        if (filter.DepartmentId.HasValue) query = query.Where(e => e.DepartmentId == filter.DepartmentId.Value);
        if (filter.VendorId.HasValue) query = query.Where(e => e.VendorId == filter.VendorId.Value);
        if (filter.CustomerId.HasValue) query = query.Where(e => e.Shipment != null && e.Shipment.CustomerId == filter.CustomerId.Value);
        if (filter.Status.HasValue) query = query.Where(e => e.Shipment != null && e.Shipment.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Destination))
            query = query.Where(e => e.Shipment != null && e.Shipment.DestinationCity.Contains(filter.Destination));
        return query;
    }
}
