# Business Intelligence (BI) & Reporting Design

## Overview
The BI module (`BiReportingService`) provides management with a consolidated, real-time view of company performance across all four required dashboard categories: **Executive**, **Operations**, **Finance**, and **Vendor**.

## Shared Filter Contract (`DashboardFilter`)
All four dashboard endpoints (`GET /api/reports/executive`, `operations`, `finance`, `vendors`) and `GET /api/reports/export/shipments.csv` accept the same `DashboardFilter` query model:
- `fromDate` / `toDate`: Date range applied to shipment creation, invoice issue date, and expense date.
- `departmentId`: Filters department-scoped costs (`Expenses`). *(Note: Facility-level `WarehouseUtilization` and `CustomerInvoice` totals are company/shipment-wide and ignore `departmentId`.)*
- `customerId`: Filters shipments, invoices, and shipment-linked expenses by customer.
- `vendorId`: Filters shipments by assigned vendor, vendor invoices, and vendor expenses.
- `status`: Filters by `ShipmentStatus` across shipments, shipment-linked invoices, and shipment-linked expenses.
- `destination`: Filters by destination city substring.

## Dashboard Categories & Calculation Definitions
1. **Executive Dashboard:** `TotalShipments`, `ShipmentsInProgress`, `DeliveredShipments`, `DelayedShipments`, `TotalRevenue` (sum of non-cancelled `CustomerInvoice.SubTotal`), `TotalExpenses` (sum of `Expense.Amount`), `EstimatedProfit` (`TotalRevenue - TotalExpenses`), `OutstandingCustomerInvoices` (sum of `TotalAmount - PaidAmount` for unpaid invoices).
2. **Operations Dashboard:** `ShipmentsByStatus`, `AverageDeliveryHours`, `DelayedByCarrier`, `VolumeByDestination`, `WarehouseUtilization`.
3. **Finance Dashboard:** `RevenueByMonth`, `ExpensesByMonth`, `NetProfit`, `OutstandingReceivables`, `OutstandingVendorPayables` (sum of unpaid `VendorInvoice` balances), `RevenueByCustomer`.
4. **Vendor Dashboard:** `ShipmentsCount`, `LateDeliveries`, `TotalCost`, `PerformanceScore`.

## Query Performance, Consistency & Exports
- **Database-Side Aggregation:** `BiReportingService` uses EF Core `CountAsync`, `SumAsync`, and `GroupBy` projections rather than loading full entity graphs into memory.
- **Data Consistency:** All dashboard numbers are computed directly from the same ACID transactional tables used by Sales, Operations, Procurement, and Finance—verified by automated test `BI_Dashboard_Filters_And_SourceRecord_Consistency`.
- **Drill-Down & Exports:** Clicking Executive KPI cards navigates to `/operations` with matching status filters. Exports include CSV/Excel (`GET /api/reports/export/shipments.csv`) and Print/PDF (`@media print` stylesheet).
