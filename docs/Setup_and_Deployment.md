# Setup & Deployment Guide

## Prerequisites
- **.NET 8 SDK** (`8.0.x`)
- **SQL Server** or **SQL Server LocalDB** (`(localdb)\mssqllocaldb`)
- **Node.js** (v20+) & **npm**

## 1. Backend Setup (`ShipmentERP`)
```powershell
cd ShipmentERP
dotnet restore
dotnet build
# Apply EF Core SQL Server migrations (also runs automatically on API startup)
dotnet ef database update -p ShipmentERP.Infrastructure -s ShipmentERP.API
# Run the API on http://localhost:5000
dotnet run --project ShipmentERP.API --urls "http://localhost:5000"
```
- Swagger UI is available at `http://localhost:5000/swagger`.
- On first startup, `SeedData.InitializeAsync` populates all departments, roles, demo users, customers, vendors, warehouses, and sample shipments.

## 2. Frontend Setup (`ShipmentERP.Frontend`)
```powershell
cd ShipmentERP.Frontend
npm install
npm start
```
- Open `http://localhost:4200` in your browser.
- Use any demo login button on the login screen (e.g., `admin`, `manager`, `sales`, `ops`, `warehouse`, `procurement`, `finance`, `hr` — password: `Password123!`).

## 3. Running Automated Tests
```powershell
cd ShipmentERP
dotnet test
```

## 4. Simulated vs. Production Integrations
- `SimulatedFedExAdapter` / `SimulatedDhlAdapter` (`ICarrierApiAdapter`): Replace with `HttpClient` calls to FedEx/DHL REST APIs with OAuth2 credentials in `appsettings.json`.
- `SimulatedEmailAdapter` (`IEmailNotificationAdapter`): Replace with SendGrid/Amazon SES/SMTP.
- `SimulatedPaymentGatewayAdapter` (`IPaymentGatewayAdapter`): Replace with Stripe/Adyen SDK.
