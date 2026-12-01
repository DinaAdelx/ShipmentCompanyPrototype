# GlobalTrans ShipmentERP Prototype

An integrated **Enterprise Resource Planning (ERP)** prototype for a shipment and logistics company (**GlobalTrans Logistics Corp.**), built with **.NET 8 (Clean Architecture Modular Monolith)**, **Entity Framework Core / SQL Server LocalDB**, and **Angular 18**.

Rather than isolated CRUD screens, the system connects **Management, Sales & CRM, Operations, Warehouse & Inventory, Procurement, Finance, Human Resources, Vendors, and Administration** through shared master data, configurable approval workflows, automated audit logging, real-time notifications, and aggregated Business Intelligence (BI) dashboards.

---

## Technology Stack
- **Backend:** .NET 8 Web API, Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`), Entity Framework Core 8, SQL Server LocalDB, JWT Bearer Authentication, SignalR, Swagger/OpenAPI
- **Frontend:** Angular 18 (Standalone Components, Signals, HttpClient Interceptor)
- **Testing:** xUnit, FluentAssertions, `WebApplicationFactory<Program>` with SQLite in-memory database

---

## Project Structure

```
ShipmentCompanyPrototype/
├── ShipmentERP/                        # .NET 8 Clean Architecture Solution
│   ├── ShipmentERP.Domain/             # Entities (29+), Enums, ValueObjects, BusinessRules
│   ├── ShipmentERP.Application/        # Cross-department workflows, Approvals, BI Reporting
│   ├── ShipmentERP.Infrastructure/     # EF Core DbContext, Migrations, SeedData, Adapters
│   ├── ShipmentERP.API/                # Controllers, JWT Auth, SignalR Hub, Middleware
│   └── ShipmentERP.Tests/              # Unit & End-to-End Acceptance Tests (ERP-01..ERP-15)
├── ShipmentERP.Frontend/               # Angular 18 SPA (All 9 Department Modules + BI)
├── docs/                               # 12 Research, Architecture, ERD, BI & Testing Docs + Walkthrough
├── ShipmentERP.postman_collection.json # Postman API Testing Collection
└── README.md
```

---

## Quick Start

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- SQL Server or SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- [Node.js](https://nodejs.org/) (v20+) & npm

### 1. Start the Backend API
```powershell
cd ShipmentERP
dotnet run --project ShipmentERP.API
```
- The API starts on **`http://localhost:5130`** (Swagger UI at `http://localhost:5130/swagger`).
- On first startup, EF Core automatically applies SQL Server migrations and runs `SeedData.InitializeAsync` to populate departments, roles, users, customers, vendors, warehouses, inventory, and sample shipments.

### 2. Start the Angular Frontend
```powershell
cd ShipmentERP.Frontend
npm install
npx ng serve --port 4200
```
*(If port `4200` is already in use, run `npx ng serve --port 4205` — the backend CORS policy allows any `localhost` port.)*

Open **`http://localhost:4200`** (or `4205`) in your browser.

---

## Demo Accounts
All seeded users share the password **`Password123!`** (quick-login buttons are also available on the Login screen):

| Username | Role | Department | Access Scope |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin` | Administration | Full access to all modules, users, policies & audit logs |
| `manager` | `Manager` | Management | BI Dashboards, Approval decisions, cross-dept oversight |
| `sales` | `SalesRep` | Sales & CRM | Customers, Quotations, Sales Orders, BI Dashboards |
| `ops` | `OperationsCoordinator` | Operations | Shipments, Warehouse Check, Driver/Carrier Assignment, Tracking |
| `warehouse` | `WarehouseStaff` | Warehouse | Warehouses, Inventory Items & Movements |
| `procurement` | `ProcurementOfficer` | Procurement | Vendors, Purchase Requests, Purchase Orders |
| `finance` | `FinanceAccountant` | Finance | Customer Invoices, Payments, Expenses, Profitability |
| `hr` | `HROfficer` | Human Resources | Employees, Drivers, Attendance |

---

## Running Automated Tests
```powershell
cd ShipmentERP
dotnet test
```
All **10 automated tests** (domain unit tests + end-to-end tests covering `ERP-01` through `ERP-15`) run against an isolated SQLite in-memory database.

---

## Documentation Index
- [Application Walkthrough](docs/Walkthrough.md) — Step-by-step guide through the full end-to-end ERP lifecycle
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
