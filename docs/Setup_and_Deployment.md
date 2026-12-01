# Setup & Deployment Guide

## Prerequisites
- **.NET 8 SDK** (`8.0.x`)
- **SQL Server** or **SQL Server LocalDB** (`(localdb)\mssqllocaldb`)
- **Node.js** (v20+) & **npm** *(only required when rebuilding the Angular frontend)*

## Single-Process Local Run (Recommended)
The compiled Angular frontend is already built into `ShipmentERP/ShipmentERP.API/wwwroot` and served directly by the .NET 8 API. You only need **one running process**:

```powershell
cd ShipmentERP
dotnet run --project ShipmentERP.API
```
- Open **`http://localhost:5130`** in your browser to use the full Angular ERP application.
- Swagger API documentation is at **`http://localhost:5130/swagger`**.
- On first startup, EF Core automatically applies SQL Server migrations and seeds demo data.

## Rebuilding the Angular Frontend into `wwwroot`
If you modify files inside `ShipmentERP/ShipmentERP.Frontend`:
```powershell
cd ShipmentERP/ShipmentERP.Frontend
npm install
npm run build
```
`angular.json` outputs the compiled bundle directly to `../ShipmentERP.API/wwwroot`.

## Configuration & Secrets
- `appsettings.json` does **not** store any production JWT signing secret.
- Local development uses `appsettings.Development.json` (`Jwt:Key`). For production, set the `JWT_KEY` environment variable or .NET User Secrets (`dotnet user-secrets set "Jwt:Key" "<secret>"`).

## Running Automated Tests
```powershell
cd ShipmentERP
dotnet test
```

## Demo Accounts (Local/Demo Only)
Password for all demo accounts: **`Password123!`** (`admin`, `manager`, `sales`, `ops`, `warehouse`, `procurement`, `finance`, `hr`).
