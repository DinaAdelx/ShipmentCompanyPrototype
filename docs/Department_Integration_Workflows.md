# Department Integration & Business Workflows

## End-to-End 16-Step Business Scenario
1. **Sales** receives a shipment request from a customer (`Customer` master record).
2. **Sales** creates a `Quotation` (`Draft`) and submits it for approval (`PendingApproval`), creating an `ApprovalRequest`.
3. **Management** approves the `ApprovalRequest`; **Sales** converts the approved `Quotation` into a `SalesOrder` (`Confirmed`) and notifies **Operations**.
4. **Operations** converts the `SalesOrder` into a `Shipment` (`Created`).
5. **Operations** checks **Warehouse** availability (`WarehouseChecked`).
6. If external transportation is required, **Operations** notifies **Procurement**, which creates a `PurchaseRequest` / `PurchaseOrder`.
7. **Procurement** selects a `Vendor`/carrier and submits the `PurchaseOrder` for approval.
8. **Management** approves the `PurchaseOrder` according to `ApprovalPolicy`.
9. **Operations** assigns the `Driver` and/or `Vendor` (and invokes `ICarrierApiAdapter` for external booking) -> `CarrierAssigned`.
10. **Warehouse** & **Operations** record the shipment dispatch (`Dispatched`), creating an `Outbound` `InventoryMovement`.
11. Shipment status progresses (`InTransit` -> `OutForDelivery` -> `Delivered`, or `Delayed`/`Exception`) with every change logged in `ShipmentTracking`.
12. **Customer** receives shipment dispatch and delivery notifications (`Notification` + `IEmailNotificationAdapter`).
13. **Operations** records delivery confirmation (`Delivered`) and releases the assigned `Driver` back to `Available`.
14. **Finance** generates the `CustomerInvoice` linked to the `Customer` and `Shipment`.
15. **Finance** records vendor `Expense` and `Payment` transactions linked to the `Shipment` and `Vendor`.
16. **Management** views real-time shipment revenue, costs, and profit in the **BI Dashboards**.

## Integration Rules Enforced
- **Zero Master Data Duplication:** `Customer`, `Vendor`, `Employee`, and `Warehouse` exist in single authoritative tables referenced by foreign keys.
- **Configurable Approvals:** `ApprovalPolicy` defines `RequiredRoleId` and `MinAmountThreshold` per `DepartmentId` and `EntityType`.
- **Traceable Lifecycle & Audit:** `ShipmentLifecycleRules` enforces valid state transitions; `AuditAndNotificationService` writes `AuditLog` entries for every key action.

---

## Sequence Diagram 1: Order-to-Shipment & Warehouse Dispatch

```mermaid
sequenceDiagram
    actor Sales
    actor Manager
    actor Operations
    participant Warehouse
    participant Approvals

    Sales->>Approvals: Submit Quotation (QT-2026-xxxx)
    Approvals-->>Manager: Notify ApprovalRequired
    Manager->>Approvals: Approve Quotation
    Sales->>Sales: Convert Quotation -> SalesOrder
    Sales-->>Operations: Notify New SalesOrder
    Operations->>Operations: Create Shipment from SalesOrder
    Operations->>Warehouse: Check Warehouse Capacity
    Warehouse-->>Operations: Capacity Verified (WarehouseChecked)
    Operations->>Warehouse: Dispatch Shipment (Decrement Inventory, Log Outbound Movement)
```

## Sequence Diagram 2: External Carrier Procurement & Approval

```mermaid
sequenceDiagram
    actor Operations
    actor Procurement
    actor Manager
    participant CarrierAPI as ICarrierApiAdapter (FedEx/DHL)

    Operations-->>Procurement: Notify External Carrier Needed
    Procurement->>Procurement: Create PurchaseOrder (Draft)
    Procurement->>Manager: Submit PO for Approval (ApprovalPolicy)
    Manager->>Procurement: Approve PurchaseOrder
    Operations->>CarrierAPI: BookShipmentAsync(TrackingNumber, Route, Weight)
    CarrierAPI-->>Operations: ExternalReference (FDX-xxxx / DHL-xxxx)
    Operations->>Operations: Record ShipmentAssignment & Transition to CarrierAssigned
```

## Sequence Diagram 3: Delivery, Invoicing & BI Profitability

```mermaid
sequenceDiagram
    actor Operations
    actor Finance
    participant Email as IEmailNotificationAdapter
    participant BI as BiReportingService
    actor Management

    Operations->>Operations: Transition Shipment -> Delivered
    Operations-->>Email: Send Delivery Confirmation to Customer
    Operations-->>Finance: Notify Ready for Invoicing
    Finance->>Finance: Generate CustomerInvoice (Linked to ShipmentId)
    Finance->>Finance: Record Vendor Expense (Linked to ShipmentId & VendorId)
    Management->>BI: Query Executive & Finance Dashboards
    BI-->>Management: Aggregated Revenue, Expenses, Net Profit & KPIs
```
