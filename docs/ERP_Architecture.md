# Technical Architecture (`ShipmentERP`)

## Architecture Style: Clean Architecture Modular Monolith
We selected a **Modular Monolith** structured with **Clean Architecture** (`Domain`, `Application`, `Infrastructure`, `API`) rather than distributed microservices.

### Justification
- **ACID Cross-Department Transactions:** Order-to-shipment, warehouse inventory deduction, and invoice generation require strict transactional consistency without distributed 2PC/Saga overhead at prototype scale.
- **Shared Master Data:** Eliminates network-induced eventual consistency issues for `Customer`, `Vendor`, and `Employee` lookups.
- **Clear Extraction Path:** Each business domain (`Sales`, `Shipments`, `Warehouses`, `Procurement`, `Finance`, `HR`, `Reporting`) is isolated in its own `Application` service folder and communicates via `IApplicationDbContext` and `AuditAndNotificationService`, allowing future extraction into microservices if scale demands it.

## Solution Layers & Module Boundaries
1. **`ShipmentERP.Domain`:** Zero external dependencies. Contains Entities, Enums, ValueObjects (`Address`, `Money`), and `ShipmentLifecycleRules` (`DomainException`).
2. **`ShipmentERP.Application`:** Depends only on `Domain` and EF Core abstractions (`IApplicationDbContext`). Contains all business workflows (`SalesService`, `ShipmentService`, `WarehouseService`, `ProcurementService`, `FinanceService`, `HrService`, `ApprovalService`, `BiReportingService`).
3. **`ShipmentERP.Infrastructure`:** Implements `IApplicationDbContext` (`ShipmentErpDbContext` on SQL Server), EF Core Migrations, `SeedData`, `PasswordHasher`, `JwtTokenService`, `OverdueInvoiceMonitorJob` (`BackgroundService`), and pluggable external adapters (`SimulatedFedExAdapter`, `SimulatedDhlAdapter`, `SimulatedEmailAdapter`, `SimulatedPaymentGatewayAdapter`).
4. **`ShipmentERP.API`:** Thin ASP.NET Core 8 controllers, `ExceptionHandlingMiddleware`, `NotificationHub` (SignalR), JWT Bearer authentication, and department/role authorization policies.
5. **`ShipmentERP.Frontend`:** Angular 18 standalone SPA organized by department modules.

## Cross-Cutting Concerns
- **Authentication & Authorization:** Stateless JWT Bearer tokens containing `Role`, `Department`, `DepartmentId`, and `Permission` claims. Backend enforces policies (`SalesAccess`, `OperationsAccess`, `WarehouseAccess`, `ProcurementAccess`, `FinanceAccess`, `HrAccess`, `ApprovalAccess`, `AdminAccess`) on every controller/endpoint—never relying on frontend guards alone.
- **External API Integration:** All third-party integrations sit behind `ICarrierApiAdapter`, `IEmailNotificationAdapter`, and `IPaymentGatewayAdapter`. Adding a new carrier (e.g., UPS/DHL) only requires registering a new `ICarrierApiAdapter` implementation in DI without touching workflow code (verified by test `ERP-15`).
- **Error Handling & Logging:** `ExceptionHandlingMiddleware` maps `DomainException` to HTTP 400 with structured `{ error, code }` JSON and logs unhandled exceptions as HTTP 500.
- **Transaction Management:** EF Core `SaveChangesAsync` wraps unit-of-work state changes + `AuditLog` inserts in a single database transaction per workflow step.
- **Scalability Considerations:** Read-heavy BI endpoints use server-side projections and aggregations; SignalR can be scaled horizontally with a Redis backplane; `BackgroundService` jobs can be moved to Hangfire/Azure Functions.
