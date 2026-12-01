# GlobalTrans ShipmentERP Prototype

An integrated **Enterprise Resource Planning (ERP)** prototype for a shipment and logistics company (**GlobalTrans Logistics Corp.**), built with **.NET 8 (`net8.0`)**, **Entity Framework Core / SQL Server LocalDB**, and **Angular 18** served directly from the .NET 8 API (`wwwroot`).

---

## Single-Process Quick Start

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- SQL Server or SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- [Node.js](https://nodejs.org/) (v20+) & npm *(only needed if rebuilding the Angular source)*

### Run the Application (One Command)
```powershell
cd ShipmentERP
dotnet run --project ShipmentERP.API
```
- Open **`http://localhost:5130`** in your browser — the .NET 8 API serves the compiled Angular frontend from `wwwroot` with SPA route fallback, alongside `/api/*` endpoints and `/swagger`.
- On first startup, EF Core automatically applies SQL Server migrations and seeds all departments, roles, demo users, customers, vendors, warehouses, inventory, and sample shipments.

### Rebuilding the Angular Frontend (Optional)
```powershell
cd ShipmentERP/ShipmentERP.Frontend
npm install
npm run build   # Outputs directly to ShipmentERP.API/wwwroot
```

---

## Project Structure

```text
ShipmentCompanyPrototype/
├── ShipmentERP/                        # Single Top-Level .NET 8 Solution Folder
│   ├── ShipmentERP.slnx
│   ├── ShipmentERP.Domain/             # Entities (29+), Enums, ValueObjects, BusinessRules
│   ├── ShipmentERP.Application/        # Cross-department workflows, Approvals, BI Reporting
│   ├── ShipmentERP.Infrastructure/     # EF Core DbContext, Migrations, SeedData, Adapters
│   ├── ShipmentERP.API/                # Controllers, JWT Auth, SignalR Hub, Static Hosting
│   │   └── wwwroot/                    # Compiled Angular SPA served by .NET 8 API
│   ├── ShipmentERP.Frontend/           # Angular 18 Source (9 Department Modules + BI)
│   └── ShipmentERP.Tests/              # Unit, BI & End-to-End Tests (ERP-01..ERP-15)
├── docs/                               # 12 Required Docs + Full Walkthrough
├── ShipmentERP.postman_collection.json # Postman API Testing Collection
└── README.md
```

---

## Demo Accounts (Local/Demo Only)
All seeded users share the password **`Password123!`** (quick-login buttons are on the Login screen):

| Username | Role | Department | Access Scope |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin` | Administration | Full access to all modules, users, policies & audit logs |
| `manager` | `Manager` | Management | BI Dashboards, Approval decisions, cross-dept oversight |
| `sales` | `SalesRep` | Sales & CRM | Customers, Contacts, Quotations, Sales Orders, BI |
| `ops` | `OperationsCoordinator` | Operations | Shipments, Warehouse Check, Driver/Carrier Assignment, Tracking |
| `warehouse` | `WarehouseStaff` | Warehouse | Warehouses, Inventory Items & Movements |
| `procurement` | `ProcurementOfficer` | Procurement | Vendors, Contracts, PRs, POs, Vendor Invoices |
| `finance` | `FinanceAccountant` | Finance | Customer Invoices, Vendor Payables, Payments, Expenses, P&L |
| `hr` | `HROfficer` | Human Resources | Employees, Drivers, Attendance |

---

## Running Automated Tests
```powershell
cd ShipmentERP
dotnet test
```
All **11 automated tests** (domain unit tests, BI consistency tests, and `ERP-01`..`ERP-15` acceptance tests) pass.

---

## Documentation Index
- [Application Walkthrough](docs/Walkthrough.md)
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
