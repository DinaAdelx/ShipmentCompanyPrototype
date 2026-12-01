# Shipment & Logistics Company Business Analysis

## Company Scenario: GlobalTrans Logistics Corp.
GlobalTrans Logistics Corp. receives shipment requests from B2B customers, issues quotations, converts approved quotations into sales orders, coordinates internal fleet drivers and external carriers, manages regional warehouses and packaging/goods inventory, procures external transportation via purchase orders, bills customers, settles vendor invoices, and monitors profitability via executive BI dashboards.

## Departmental Responsibilities & Shared Data

### 1. Management
- **Scope:** Company-wide BI dashboards, financial and operational KPIs, approval oversight, and exception monitoring.
- **Dependencies:** Aggregates live data from Sales, Operations, Warehouse, Procurement, and Finance.

### 2. Sales & CRM
- **Scope:** Master `Customer` and `CustomerContact` records, `Quotation` creation, approval submission, and conversion to `SalesOrder`.
- **Integration:** Owns Customer master data; hands off confirmed `SalesOrder` records to Operations.

### 3. Operations & Shipment Management
- **Scope:** Creating `Shipment` records from `SalesOrder`, warehouse capacity checks, assigning `Driver` and/or `Vendor` (and external carrier APIs), tracking lifecycle transitions (`ShipmentTracking`), delivery confirmation, and delay/exception handling.
- **Integration:** Consumes `SalesOrder` from Sales, `Driver` from HR, `Warehouse` from Warehouse, and `Vendor` from Procurement/Vendors.

### 4. Warehouse & Inventory
- **Scope:** Managing `Warehouse` hubs, `InventoryItem` stock levels, and `InventoryMovement` (Inbound, Outbound, Transfer, Damaged, Adjustment) tied to `ShipmentId`.
- **Integration:** Automatically decrements stock and logs `Outbound` movements when Operations dispatches a shipment.

### 5. Procurement
- **Scope:** `PurchaseRequest`, `PurchaseOrder`, vendor evaluation, approval submission, and `VendorInvoice` matching.
- **Integration:** Triggered when Operations flags a shipment as requiring an external carrier; approved POs link directly to `ShipmentId` and `VendorId`.

### 6. Finance & Accounting
- **Scope:** `CustomerInvoice` generation from delivered shipments, `Payment` receipts/disbursements, `Expense` recording, Accounts Receivable/Payable, and shipment-level Profit & Loss.
- **Integration:** Links revenue (`CustomerInvoice`) and costs (`Expense`/`VendorInvoice`) to `ShipmentId` to compute exact margin.

### 7. Human Resources (HR)
- **Scope:** `Employee` records, `Department` assignments, `Driver` fleet profiles (license, vehicle, availability status), and attendance tracking.
- **Integration:** Provides `Driver` master records to Operations; driver status toggles between `Available` and `OnTrip`.

### 8. Vendor & Partner Management
- **Scope:** `Vendor` registration, `VendorContract` SLA terms, service rates (`BaseRatePerKg`), and `PerformanceScore` tracking.
- **Integration:** Shared across Procurement (POs), Operations (Carrier Assignments), and Finance (Expenses & Vendor Invoices).

### 9. Administration & Security
- **Scope:** `User`, `Role`, `Permission`, `Department` access policies, configurable `ApprovalPolicy` thresholds, `Notification` routing, and immutable `AuditLog` tracking.
