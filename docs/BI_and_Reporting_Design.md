# Business Intelligence (BI) & Reporting Design

## Overview
The BI module (`BiReportingService`) provides management with a consolidated, real-time view of company performance across all four required dashboard categories: **Executive**, **Operations**, **Finance**, and **Vendor**.

## Dashboard Categories & Metrics
1. **Executive Dashboard (`GET /api/reports/executive`):**
   - Total Shipments, Shipments in Progress, Delivered Shipments, Delayed/Exception Shipments.
   - Total Revenue, Total Expenses, Estimated Profit (`Revenue - Expenses`), Outstanding Customer Invoices.
2. **Operations Dashboard (`GET /api/reports/operations`):**
   - Shipments grouped by `Status`, Average Delivery Time (hours from `DispatchedAt` to `ActualDeliveryDate`), Delayed Shipments by Carrier, Shipment Volume by Destination, and Warehouse Utilization (`UsedUnits / CapacityUnits * 100`).
3. **Finance Dashboard (`GET /api/reports/finance`):**
   - Revenue by Month, Expenses by Month, Net Profit & Loss, Outstanding Receivables, Outstanding Vendor Payables, and Revenue by Customer.
4. **Vendor Dashboard (`GET /api/reports/vendors`):**
   - Shipments per Vendor, Late/Exception Deliveries per Vendor, Total Vendor Costs, and Vendor Performance Score.

## Filtering, Drill-Down & Export
- **Filters:** `fromDate`, `toDate`, `customerId`, `vendorId`, `status`, and `destination`.
- **Drill-Down:** Clicking KPI cards (e.g., Total Shipments or Delayed Shipments) in the Angular Dashboard navigates directly to `/operations` pre-filtered to the underlying shipment records.
- **Exports:**
  - **CSV/Excel Export:** `GET /api/reports/export/shipments.csv` streams a filtered CSV file directly from the backend.
  - **PDF Export:** Dedicated `@media print` CSS rules in `styles.css` format the dashboard cleanly for browser Print-to-PDF.

## Data Consistency & Performance
- **No Fake Hardcoded Numbers:** Every metric is computed directly from the authoritative transactional tables (`Shipments`, `CustomerInvoices`, `VendorInvoices`, `Expenses`, `Warehouses`, `Vendors`).
- **Server-Side Aggregation:** `BiReportingService` executes filtered LINQ projections and server-side groupings rather than loading full entity graphs into the Angular frontend.
- **Real-Time Consistency:** Because the system uses a Modular Monolith with a single ACID database, any shipment delivery, expense entry, or invoice generation is immediately reflected in the next BI query.
