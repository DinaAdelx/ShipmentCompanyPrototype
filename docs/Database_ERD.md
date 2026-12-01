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

## Complete Entity Catalog (All 29+ Required Entities)

| Entity | Business Purpose | Primary Key | Key Foreign Keys |
| :--- | :--- | :--- | :--- |
| `Company` | Top-level legal entity & currency | `Id` | — |
| `Department` | Organizational unit (Sales, Ops, Finance, etc.) | `Id` | `CompanyId` -> `Company` |
| `Role` | Security role for RBAC | `Id` | — |
| `Permission` | Fine-grained capability code | `Id` | — |
| `RolePermission` | Many-to-many Role <-> Permission join | `(RoleId, PermissionId)` | `RoleId`, `PermissionId` |
| `User` | Authenticated system account | `Id` | `RoleId`, `DepartmentId` |
| `Employee` | HR staff master record | `Id` | `DepartmentId`, `UserId?` |
| `Driver` | Fleet driver extension of Employee | `Id` | `EmployeeId` (1:1) |
| `Customer` | B2B customer master record | `Id` | — |
| `CustomerContact` | Customer contacts & communication log | `Id` | `CustomerId` |
| `Quotation` | Priced shipment request | `Id` | `CustomerId` |
| `SalesOrder` | Confirmed order from approved quotation | `Id` | `QuotationId` (1:1), `CustomerId` |
| `Warehouse` | Physical storage/dispatch hub | `Id` | — |
| `InventoryItem` | Stock SKU inside a warehouse | `Id` | `WarehouseId` |
| `InventoryMovement` | Inbound/Outbound/Damaged stock ledger | `Id` | `InventoryItemId`, `WarehouseId`, `ShipmentId?` |
| `Shipment` | Core logistics execution entity | `Id` | `SalesOrderId` (1:1), `CustomerId`, `WarehouseId?` |
| `ShipmentTracking` | Immutable status/location timeline | `Id` | `ShipmentId` |
| `ShipmentAssignment` | Links Shipment to Driver and/or Vendor | `Id` | `ShipmentId`, `DriverId?`, `VendorId?` |
| `Vendor` | Carrier/supplier master record | `Id` | — |
| `VendorContract` | SLA & agreed shipment rates | `Id` | `VendorId` |
| `PurchaseRequest` | Internal request for external transport | `Id` | `ShipmentId?`, `DepartmentId` |
| `PurchaseOrder` | Formal vendor commitment | `Id` | `PurchaseRequestId?` (1:1), `VendorId`, `ShipmentId?` |
| `VendorInvoice` | Accounts Payable bill from vendor | `Id` | `VendorId`, `PurchaseOrderId` |
| `CustomerInvoice` | Accounts Receivable bill to customer | `Id` | `CustomerId`, `ShipmentId` |
| `Payment` | Cash receipt or vendor disbursement | `Id` | `CustomerInvoiceId?`, `VendorInvoiceId?` |
| `Expense` | Operational/carrier cost per shipment | `Id` | `ShipmentId?`, `VendorId?`, `DepartmentId` |
| `ApprovalPolicy` | Configurable threshold by Dept & Role | `Id` | `DepartmentId`, `RequiredRoleId` |
| `ApprovalRequest` | Active approval workflow instance | `Id` | `DepartmentId`, `RequiredRoleId` |
| `ApprovalHistory` | Audit trail of approval decisions | `Id` | `ApprovalRequestId` |
| `Notification` | In-app/real-time alert | `Id` | `TargetUserId?`, `TargetDepartmentId?` |
| `AuditLog` | Immutable compliance/activity log | `Id` | `UserId?` |

## Indexes & Data Integrity Constraints
- **Unique Indexes:** `Company.Code`, `Department.Code`, `Role.Name`, `Permission.Code`, `User.Username`, `User.Email`, `Employee.EmployeeCode`, `Customer.CustomerCode`, `Vendor.VendorCode`, `Warehouse.Code`, `Quotation.QuotationNumber`, `SalesOrder.OrderNumber`, `Shipment.TrackingNumber`, `PurchaseRequest.RequestNumber`, `PurchaseOrder.PoNumber`, `CustomerInvoice.InvoiceNumber`, `VendorInvoice.InvoiceNumber`.
- **Query Performance Indexes:** `Shipment.Status` (operations/BI filtering), `AuditLog.Timestamp` (chronological audit queries).
- **Referential Integrity:** All foreign keys use `DeleteBehavior.Restrict` (`ON DELETE NO ACTION`) to prevent accidental cascading deletes and SQL Server multiple-cascade-path conflicts.
- **Precision:** All monetary and weight `decimal` properties use `DECIMAL(18,2)`.

## Status Lifecycles & Allowed/Rejected Transitions
- **Quotation:** `Draft` -> `PendingApproval` -> `Approved` / `Rejected`. *Rejected rule:* `Rejected` quotations cannot convert to `SalesOrder` (`APPROVAL_REQUIRED`).
- **SalesOrder:** `Confirmed` -> `InProgress` -> `Completed` / `Cancelled`.
- **Shipment (`ShipmentLifecycleRules`):**
  - Allowed: `Created` -> `WarehouseChecked` / `CarrierAssigned` -> `Dispatched` -> `InTransit` -> `OutForDelivery` -> `Delivered` (with `Delayed` and `Exception` branches).
  - Rejected: Direct jumps such as `Created` -> `Delivered` or transitions out of `Delivered`/`Cancelled` throw `DomainException("INVALID_SHIPMENT_TRANSITION")`.
- **PurchaseOrder:** `Draft` -> `PendingApproval` -> `Approved` / `Rejected` -> `SentToVendor` -> `Fulfilled`.
- **Invoice:** `Draft` -> `Issued` -> `PartiallyPaid` -> `Paid` / `Overdue` / `Cancelled`.

## Sample Seed Data Relationships
`SeedData.InitializeAsync` creates 1 `Company` (`GTL-01`), 8 `Department` records, 8 `Role` records, 9 `Permission` records, 8 `User` accounts (password `Password123!`), 4 `Employee` records (2 linked 1:1 to `Driver`), 2 `Customer` records with `CustomerContact`s, 2 `Vendor` records (`FedEx`, `DHL`) with 1 `VendorContract`, 2 `Warehouse` hubs (`WH-EWR`, `WH-ORD`) with `InventoryItem`s, 3 `ApprovalPolicy` rules, and 2 end-to-end `Shipment` chains (`SHP-2026-0001` Delivered + Invoiced + Paid + Expensed; `SHP-2026-0002` InTransit) so BI dashboards match underlying records from first boot.
