# GlobalTrans ShipmentERP — Full Application Walkthrough

This walkthrough guides you through the complete **16-step end-to-end cross-departmental workflow**, demonstrating how **Sales, Management, Operations, Warehouse, Procurement, Finance, HR, Vendors, and BI** operate on shared data rather than isolated CRUD screens.

---

## Before You Begin
1. Start the backend (`cd ShipmentERP && dotnet run --project ShipmentERP.API`) — running at `http://localhost:5130`.
2. Start the frontend (`cd ShipmentERP.Frontend && npx ng serve --port 4205`) — open `http://localhost:4205`.
3. Every seeded account uses password **`Password123!`**.

---

## Step 1: Login & Role-Based Access (`admin` / `sales`)
1. On the **Login** page, click **`sales`** (or enter `sales` / `Password123!`).
2. Notice the top bar displays **Marcus Chen — Sales & CRM • SalesRep**.
3. If you try navigating to **Finance** or **Admin** while logged in as `sales` or `warehouse`, the backend enforces `[Authorize(Policy = "...")]` and returns `403 Forbidden` (verified by `ERP-11`).

---

## Step 2: Sales Creates a Quotation & Submits for Approval (`Sales & CRM`)
1. Go to **Sales & CRM** (`/sales`).
2. Under **Create Quotation (Shipment Request)**:
   - Select customer **Apex Electronics Inc.**
   - Origin: `Newark, NJ` | Destination: `Dallas, TX`
   - Cargo: `Industrial Valves` | Weight: `600` kg | Quoted Amount: `2900`
   - Click **Create Quotation** (`QT-2026-0003` is created in `Draft` status).
3. Click **Submit for Approval** on `QT-2026-0003`.
   - `ApprovalService` checks `ApprovalPolicy` for the Sales department (`MinAmountThreshold = $1,000`, `RequiredRole = Manager`), creates an `ApprovalRequest`, logs an `AuditLog` entry, and sends a `Notification` to Management.

---

## Step 3: Management Approves the Quotation (`Admin & Approvals`)
1. Click **Logout**, then quick-login as **`manager`** (Elena Vance, VP Operations).
2. Click **Notifications** in the top bar — you will see `"Approval Required: QT-2026-0003"`.
3. Go to **Admin & Approvals** (`/admin`).
4. In the **Approval Queue**, click **Approve** next to `QT-2026-0003`.
   - *(Try clicking **Reject** on a test quotation to see `ERP-12`: rejected quotations are blocked from converting to Sales Orders.)*

---

## Step 4: Sales Converts Quotation to Sales Order (`Sales & CRM`)
1. Switch back to **`sales`** (or stay as **`manager`**, who has `Sales.Manage` permission).
2. Go to **Sales & CRM** (`/sales`).
3. On the now-`Approved` quotation `QT-2026-0003`, click **Convert to Order**.
4. A new `SalesOrder` (`SO-2026-0003`) appears in **Sales Orders** with status `Confirmed`, and Operations is notified.

---

## Step 5: Operations Creates Shipment & Checks Warehouse (`Operations & Shipments`)
1. Log in as **`ops`** (Sarah Jenkins, Operations Coordinator).
2. Go to **Operations & Shipments** (`/operations`).
3. Under **Create Shipment from Sales Order**:
   - Enter the new **Sales Order ID** (e.g., `3`), **Warehouse ID** `1` (`WH-EWR`), check **External Carrier**, and click **Create Shipment**.
   - `SHP-2026-0003` is created in `Created` status.
4. Click **WH Check** on `SHP-2026-0003` — verifies `WH-EWR` capacity and transitions status to `WarehouseChecked`.

---

## Step 6: Procurement Issues & Approves Carrier Purchase Order (`Procurement`)
*(When `External Carrier` is required, Procurement is notified.)*
1. Log in as **`procurement`** (Priya Nair).
2. Go to **Procurement** (`/procurement`).
3. Select vendor **FedEx Freight Partner**, enter Description `Linehaul for SHP-2026-0003`, Amount `1050`, Shipment ID `3`, and click **Create PO**.
4. Click **Submit for Approval** on the new PO.
5. Log in as **`manager`**, go to **Admin & Approvals**, and **Approve** the Purchase Order.

---

## Step 7: Operations Assigns Driver & External Carrier (`Operations & Shipments`)
1. Log in as **`ops`** and open **Operations & Shipments** (`/operations`).
2. On `SHP-2026-0003`, click **Assign FedEx+Driver**.
   - Assigns an available fleet driver from HR (`Liam O'Connor`, whose status becomes `OnTrip`), links `FedEx Freight Partner`, and invokes `SimulatedFedExAdapter` (`ICarrierApiAdapter`) to generate an external tracking reference (`FDX-xxxxxxxx`).
   - Status transitions to `CarrierAssigned`.

---

## Step 8: Warehouse Dispatch & Inventory Movement (`Operations` + `Warehouse`)
1. Click **Dispatch** on `SHP-2026-0003`.
   - Status becomes `Dispatched`.
   - Automatically deducts `2` units of `PKG-PALLET-STD` from `WH-EWR` and records an `Outbound` `InventoryMovement` linked to `SHP-2026-0003`.
   - Sends a dispatch notification & simulated email to the customer.
2. Visit **Warehouse & Inventory** (`/warehouse`) to see the updated stock level and the new `Outbound` movement row.

---

## Step 9: Shipment Tracking, Delay Exception & Delivery (`Operations`)
1. On **Operations & Shipments**, click **In Transit** on `SHP-2026-0003`.
2. Optional: Click **Flag Delay** to simulate `ERP-13` (transitions to `Delayed` and sends a `DelayException` alert to Management).
3. Click **Deliver** to complete delivery (`Delivered`).
   - Records `ActualDeliveryDate` and delivery confirmation note.
   - Marks `SO-2026-0003` as `Completed` and releases the assigned driver back to `Available`.
   - Notifies Finance that the shipment is ready for invoicing.
4. Click **Timeline** on `SHP-2026-0003` to inspect the full `ShipmentTracking` history.

---

## Step 10: Finance Invoicing, Expenses & Profitability (`Finance & Accounting`)
1. Log in as **`finance`** (Robert Alverez).
2. Go to **Finance & Accounting** (`/finance`).
3. Enter Shipment ID `3` and click **Generate Invoice** -> creates `INV-2026-0002` (`$2,900.00` + 8% tax = `$3,132.00`).
4. Click **Pay Full** on `INV-2026-0002` -> invokes `SimulatedPaymentGatewayAdapter` and marks the invoice `Paid`.
5. Under **Record Vendor / Shipment Expense**, enter Shipment ID `3`, Category `CarrierCost`, Description `FedEx linehaul`, Amount `1050`, and click **Record Expense**.
6. Click **Check Profitability** for Shipment ID `3`:
   - **Revenue:** `$2,900.00` | **Expenses:** `$1,050.00` | **Profit:** `$1,850.00` (**63.79% margin**).

---

## Step 11: Executive BI Dashboards & Audit Trail (`Management` / `Admin`)
1. Log in as **`manager`** or **`admin`**.
2. Go to **BI Dashboards** (`/dashboard`):
   - **Executive Tab:** View live Total Shipments, In Progress, Delivered, Delayed, Total Revenue, Total Expenses, Estimated Profit, and Outstanding Receivables. Click any KPI card (e.g., Total Shipments or Delayed) to **drill down** to `/operations`.
   - **Operations Tab:** View Shipments by Status chart, Average Delivery Time, Warehouse Utilization, and Volume by Destination.
   - **Finance Tab:** View Revenue vs. Expenses, Net Profit, Vendor Payables, and Revenue by Customer.
   - **Vendors Tab:** View Shipments per Vendor, Late Deliveries, Total Cost, and Performance Score.
   - Use **Export CSV** or **Print / PDF** to export reports.
3. Go to **Admin & Approvals** (`/admin`) and scroll to **System Audit Log** to verify every action across all departments was recorded with username, department, timestamp, and entity details.
