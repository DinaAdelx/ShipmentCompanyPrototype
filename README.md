# GlobalTrans ShipmentERP Prototype

An integrated **Enterprise Resource Planning (ERP)** prototype for a shipment and logistics company (**GlobalTrans Logistics Corp.**), built with **.NET 8 (`net8.0`)**, **Entity Framework Core 8 / SQL Server LocalDB**, and **Angular 18** served directly from the .NET 8 API (`wwwroot`).

Instead of isolated CRUD screens, the system connects **Management, Sales & CRM, Operations, Warehouse & Inventory, Procurement, Finance, Human Resources, Vendors, and Administration** through shared master data, configurable approval workflows, automated audit logging, real-time SignalR notifications, and aggregated Business Intelligence (BI) dashboards.

---

## Architecture & Technology Stack

- **Architecture Style:** Clean Architecture **Modular Monolith** (single ACID transaction boundary across departments, zero master-data duplication).
- **Backend:** .NET 8 (`net8.0`) Web API, Entity Framework Core 8, SQL Server LocalDB (`(localdb)\mssqllocaldb`), JWT Bearer Authentication, SignalR, Swagger/OpenAPI.
- **Frontend:** Angular 18 (Standalone Components, Signals, Route Guards, `HttpClient` Interceptor) compiled directly into `ShipmentERP.API/wwwroot` and served by the .NET 8 API with SPA fallback routing.
- **Testing:** xUnit, FluentAssertions, `WebApplicationFactory<Program>` with SQLite in-memory database (12 automated unit, integration, BI, and security tests).

---

## Project Structure

```text
ShipmentCompanyPrototype/
├── ShipmentERP/                        # Single Top-Level .NET 8 Solution Folder
│   ├── ShipmentERP.slnx                # Solution file
│   ├── ShipmentERP.Domain/             # 29+ Entities, Enums, ValueObjects, ShipmentLifecycleRules
│   ├── ShipmentERP.Application/        # Workflows, Approvals, BI Reporting, Service Interfaces
│   ├── ShipmentERP.Infrastructure/     # EF Core DbContext, SQL Server Migrations, SeedData, Adapters
│   ├── ShipmentERP.API/                # Thin Controllers, JWT Auth, Policies, SignalR Hub, Middleware
│   │   ├── wwwroot/                    # Compiled Angular SPA served at http://localhost:5130/
│   │   ├── appsettings.json            # Connection string & JWT issuer/audience (no prod secret)
│   │   └── appsettings.Development.json# Local development JWT signing key
│   ├── ShipmentERP.Frontend/           # Angular 18 Source (9 Department Modules + BI Dashboards)
│   └── ShipmentERP.Tests/              # Unit, BI & End-to-End Acceptance Tests (ERP-01..ERP-15)
├── docs/                               # 12 Required Assignment Docs + Full Walkthrough
├── ShipmentERP.postman_collection.json # Postman API Testing Collection
└── README.md
```

---

## Quick Start (Single-Process Run)

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- SQL Server or SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- [Node.js](https://nodejs.org/) (v20+) & npm *(only needed if you modify and rebuild the Angular frontend)*

### 1. Run the Application
```powershell
cd ShipmentERP
dotnet run --project ShipmentERP.API
```
- **Angular Frontend:** Open **`http://localhost:5130/`** in your browser (served directly from `wwwroot`; no separate `ng serve` process needed).
- **Swagger API Explorer:** **`http://localhost:5130/swagger`**
- **Database & Seed Data:** On first startup, EF Core automatically applies SQL Server migrations and seeds all departments, roles, permissions, users, customers, vendors, warehouses, inventory, and sample shipments.

### 2. Rebuilding the Angular Frontend (Optional)
If you edit files inside `ShipmentERP/ShipmentERP.Frontend`:
```powershell
cd ShipmentERP/ShipmentERP.Frontend
npm install
npm run build   # Outputs compiled bundle directly to ../ShipmentERP.API/wwwroot
```

---

## Users, Roles, Departments & Permissions

All 8 seeded accounts use the local/demo password **`Password123!`** *(not pre-filled on the login screen—enter username and password manually)*.

| Username | Full Name | Email | Role | Department | Granted Permissions | Allowed UI Modules & Dashboards |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `admin` | System Administrator | `admin@globaltrans.com` | `Admin` | Administration (`ADMIN`) | All 9 permissions (`Dashboard.View`, `Sales.Manage`, `Operations.Manage`, `Warehouse.Manage`, `Procurement.Manage`, `Finance.Manage`, `HR.Manage`, `Approvals.Decide`, `Admin.Manage`) | **All modules**, all 4 BI tabs, User/Role/Policy Admin, Audit Logs |
| `manager` | Elena Vance (VP Operations) | `manager@globaltrans.com` | `Manager` | Management (`MGMT`) | `Dashboard.View`, `Approvals.Decide`, `Sales.Manage`, `Operations.Manage`, `Procurement.Manage`, `Finance.Manage` | All 4 BI tabs, Approvals, Sales, Operations, Warehouse, Procurement, Finance, HR, Vendors, Audit Logs |
| `sales` | Marcus Chen | `sales@globaltrans.com` | `SalesRep` | Sales & CRM (`SALES`) | `Sales.Manage`, `Dashboard.View` | **Sales & CRM** (Customers, Contacts, Communications, Quotations, Sales Orders) |
| `ops` | Sarah Jenkins | `ops@globaltrans.com` | `OperationsCoordinator` | Operations (`OPS`) | `Operations.Manage`, `Warehouse.Manage`, `Dashboard.View` | **Operations & Shipments**, **Warehouse & Inventory**, **Operations BI Tab** & CSV Export |
| `warehouse` | David Morales | `warehouse@globaltrans.com` | `WarehouseStaff` | Warehouse (`WH`) | `Warehouse.Manage` | **Warehouse & Inventory** (Warehouses, Stock Levels, Inventory Movements) |
| `procurement` | Priya Nair | `procurement@globaltrans.com` | `ProcurementOfficer` | Procurement (`PROC`) | `Procurement.Manage` | **Procurement** (PRs, POs, Vendor Invoices), **Vendors & Carriers** (Contracts, Rates), **Vendors BI Tab** |
| `finance` | Robert Alverez | `finance@globaltrans.com` | `FinanceAccountant` | Finance (`FIN`) | `Finance.Manage`, `Dashboard.View` | **Finance & Accounting** (Customer Invoices, Vendor Payables, Payments, Expenses, Profitability), **Finance BI Tab** |
| `hr` | Claire Bennett | `hr@globaltrans.com` | `HROfficer` | Human Resources (`HR`) | `HR.Manage` | **Human Resources** (Employees, Fleet Drivers, Attendance) |

---

## End-to-End Business Workflow

1. **Sales & CRM (`/sales`):** Create/select a `Customer` -> create a `Quotation` -> submit for approval (creates `ApprovalRequest` governed by `ApprovalPolicy`).
2. **Management Approval (`/admin`):** `manager` or `admin` approves or rejects the `ApprovalRequest` (rejected quotations cannot be converted).
3. **Order Conversion (`/sales`):** `sales` converts the approved `Quotation` into a `SalesOrder` (`Confirmed`) and notifies Operations.
4. **Shipment & Warehouse Check (`/operations`):** `ops` creates a `Shipment` from the `SalesOrder` and runs a Warehouse capacity check (`WarehouseChecked`).
5. **External Carrier Procurement (`/procurement`):** If external transport is needed, `procurement` creates a `PurchaseOrder` for a `Vendor` (e.g., FedEx/DHL) and submits it for `manager` approval.
6. **Driver & Carrier Assignment (`/operations`):** `ops` assigns a fleet `Driver` (from HR) and/or external `ICarrierApiAdapter` (`FEDEX` or `DHL`) -> `CarrierAssigned`.
7. **Warehouse Dispatch (`/operations` & `/warehouse`):** Dispatching deducts packaging/goods stock and logs an `Outbound` `InventoryMovement` linked to the `Shipment`.
8. **Tracking & Delivery (`/operations`):** `ShipmentLifecycleRules` enforces valid transitions (`InTransit`, `Delayed`, `Exception`, `Delivered`), logs `ShipmentTracking`, notifies Management on delays, and releases the driver on delivery.
9. **Finance & Profitability (`/finance`):** `finance` generates the `CustomerInvoice`, records customer `Payment` receipts, records vendor `Expense` & `VendorInvoice` disbursements, and calculates exact Shipment Profitability (`Revenue - Expenses`).
10. **BI Dashboards & Audit Trail (`/dashboard` & `/admin`):** Real-time aggregated metrics across Executive, Operations, Finance, and Vendor tabs with filters, drill-down, CSV/PDF export, and immutable `AuditLog` entries.

---

## Security & External Adapters

- **Mandatory Authentication:** `FallbackPolicy` in `Program.cs` requires a valid JWT on every `/api/*` endpoint and SignalR `/hubs/notifications` connection (only `POST /api/auth/login` and static SPA files are `[AllowAnonymous]`). Unauthenticated requests return `401 Unauthorized`; unauthorized department/role requests return `403 Forbidden`.
- **Frontend Auth Handling:** Tokens are stored in `sessionStorage` (cleared when the tab closes), attached via `authInterceptor`, and any `401` response clears the session and redirects to `/login`.
- **Pluggable External Adapters (`ShipmentERP.Infrastructure/ExternalIntegrations`):**
  - `ICarrierApiAdapter` -> `SimulatedFedExAdapter` (`FEDEX`), `SimulatedDhlAdapter` (`DHL`)
  - `IEmailNotificationAdapter` -> `SimulatedEmailAdapter`
  - `IPaymentGatewayAdapter` -> `SimulatedPaymentGatewayAdapter`

---

## Automated Testing

```powershell
cd ShipmentERP
dotnet test
```
*(If `ShipmentERP.API` is currently running in Debug mode in Visual Studio, run `dotnet test -c Release` to avoid file-lock conflicts.)*

- **12/12 tests passing** covering domain business rules, end-to-end workflow `ERP-01`..`ERP-15`, BI filter/source-record consistency (`BI-01`), and strict role/department/`401` access control (`SEC-01`).

---

## Documentation Index

- [Application Walkthrough](docs/Walkthrough.md) — Step-by-step UI & workflow guide
- [Introduction to ERP](docs/Introduction_to_ERP.md)
- [ERP Products Research](docs/ERP_Products_Research.md)
- [ERP Products Comparison Matrix](docs/ERP_Products_Comparison_Matrix.md)
- [ERP Pros and Cons](docs/ERP_Pros_and_Cons.md)
- [Shipment Company Business Analysis](docs/Shipment_Company_Business_Analysis.md)
- [Department Integration & Workflows](docs/Department_Integration_Workflows.md)
- [Technical Architecture](docs/ERP_Architecture.md)
- [Database Design & ERD](docs/Database_ERD.md)
- [BI & Reporting Design](docs/BI_and_Reporting_Design.md)
- [API Documentation](docs/API_Documentation.md)
- [Testing & Acceptance Report](docs/Testing_Report.md)
- [Setup & Deployment](docs/Setup_and_Deployment.md)
- [Postman Collection](ShipmentERP.postman_collection.json)
