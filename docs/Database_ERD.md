# Database Design & Entity Relationship Diagram (ERD)

## Entity Relationship Diagram (Mermaid)

```mermaid
erDiagram
    Company ||--o{ Department : has
    Department ||--o{ Employee : employs
    Department ||--o{ User : contains
    Role ||--o{ User : assigned_to
    Role ||--o{ RolePermission : grants
    Permission ||--o{ RolePermission : mapped_in
    Employee ||--o| Driver : "can be"

    Customer ||--o{ CustomerContact : has
    Customer ||--o{ Quotation : requests
    Quotation ||--o| SalesOrder : converts_to
    Customer ||--o{ SalesOrder : places
    SalesOrder ||--o| Shipment : fulfills

    Warehouse ||--o{ InventoryItem : stores
    Warehouse ||--o{ Shipment : dispatches
    InventoryItem ||--o{ InventoryMovement : tracks
    Shipment ||--o{ InventoryMovement : consumes

    Shipment ||--o{ ShipmentTracking : logs
    Shipment ||--o{ ShipmentAssignment : assigned
    Driver ||--o{ ShipmentAssignment : drives
    Vendor ||--o{ ShipmentAssignment : carries

    Vendor ||--o{ VendorContract : signs
    Shipment ||--o{ PurchaseRequest : triggers
    PurchaseRequest ||--o| PurchaseOrder : generates
    Vendor ||--o{ PurchaseOrder : receives
    PurchaseOrder ||--o{ VendorInvoice : billed_by

    Shipment ||--o{ CustomerInvoice : billed_for
    Customer ||--o{ CustomerInvoice : owes
    CustomerInvoice ||--o{ Payment : settled_by
    VendorInvoice ||--o{ Payment : paid_by
    Shipment ||--o{ Expense : incurs
    Vendor ||--o{ Expense : charged_by

    Department ||--o{ ApprovalPolicy : configures
    ApprovalRequest ||--o{ ApprovalHistory : records
```

## Key Entities, Keys & Indexes
All 29 required entities are implemented in `ShipmentERP.Domain.Entities` and mapped in `ShipmentErpDbContext`:
- **Organization & Security:** `Company`, `Department`, `User`, `Role`, `Permission`, `RolePermission`, `Employee`, `Driver`
- **Sales & CRM:** `Customer`, `CustomerContact`, `Quotation`, `SalesOrder`
- **Operations & Warehouse:** `Warehouse`, `InventoryItem`, `InventoryMovement`, `Shipment`, `ShipmentTracking`, `ShipmentAssignment`
- **Procurement & Vendors:** `Vendor`, `VendorContract`, `PurchaseRequest`, `PurchaseOrder`, `VendorInvoice`
- **Finance:** `CustomerInvoice`, `Payment`, `Expense`
- **Governance:** `ApprovalPolicy`, `ApprovalRequest`, `ApprovalHistory`, `Notification`, `AuditLog`

### Unique Indexes & Integrity Constraints
- Unique indexes on business codes: `Company.Code`, `Department.Code`, `User.Username`, `User.Email`, `Employee.EmployeeCode`, `Customer.CustomerCode`, `Vendor.VendorCode`, `Warehouse.Code`, `Quotation.QuotationNumber`, `SalesOrder.OrderNumber`, `Shipment.TrackingNumber`, `PurchaseRequest.RequestNumber`, `PurchaseOrder.PoNumber`, `CustomerInvoice.InvoiceNumber`, `VendorInvoice.InvoiceNumber`.
- Non-unique performance indexes on `Shipment.Status` and `AuditLog.Timestamp`.
- `DeleteBehavior.Restrict` on cross-module foreign keys to prevent accidental cascading deletes and SQL Server multiple-cascade-path errors.
- All `decimal` columns configured with `DECIMAL(18,2)` precision.

## Status & Lifecycle Definitions
- **Quotation:** `Draft` -> `PendingApproval` -> `Approved` / `Rejected` -> `ConvertedToOrder`
- **SalesOrder:** `Confirmed` -> `InProgress` -> `Completed` / `Cancelled`
- **Shipment:** `Created` -> `WarehouseChecked` -> `CarrierAssigned` -> `Dispatched` -> `InTransit` -> `OutForDelivery` -> `Delivered` (with `Delayed` / `Exception` branches enforced by `ShipmentLifecycleRules`).
- **Invoice:** `Draft` -> `Issued` -> `PartiallyPaid` -> `Paid` / `Overdue` / `Cancelled`

## Sample Seed Data
`SeedData.InitializeAsync` seeds 1 Company (`GlobalTrans Logistics Corp.`), 8 Departments, 8 Roles, 9 Permissions, 8 demo users (password `Password123!`), 4 Employees (2 Drivers), 2 Customers, 2 Vendors, 2 Warehouses, 2 InventoryItems, 3 ApprovalPolicies, and 2 realistic Shipments (1 Delivered + Paid, 1 InTransit) so BI dashboards display real aggregated metrics immediately on startup.
