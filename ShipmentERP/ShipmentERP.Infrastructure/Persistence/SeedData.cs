using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task InitializeAsync(ShipmentErpDbContext db, IPasswordHasher hasher)
    {
        if (await db.Companies.AnyAsync()) return;

        var company = new Company
        {
            Name = "GlobalTrans Logistics Corp.",
            Code = "GTL-01",
            TaxNumber = "US-TAX-9948120",
            Currency = "USD",
            HeadquartersAddress = "450 Harbor Blvd, Newark, NJ 07102",
            IsActive = true
        };
        db.Companies.Add(company);
        await db.SaveChangesAsync();

        var departments = new List<Department>
        {
            new() { CompanyId = company.Id, Code = "MGMT", Name = "Management", Description = "Executive leadership and BI oversight" },
            new() { CompanyId = company.Id, Code = "SALES", Name = "Sales & CRM", Description = "Customer acquisition, quotations, and orders" },
            new() { CompanyId = company.Id, Code = "OPS", Name = "Operations", Description = "Shipment lifecycle, routing, and dispatch" },
            new() { CompanyId = company.Id, Code = "WH", Name = "Warehouse", Description = "Storage, inventory, and dispatch" },
            new() { CompanyId = company.Id, Code = "PROC", Name = "Procurement", Description = "Vendor sourcing and purchase orders" },
            new() { CompanyId = company.Id, Code = "FIN", Name = "Finance", Description = "Invoicing, payables, receivables, and P&L" },
            new() { CompanyId = company.Id, Code = "HR", Name = "Human Resources", Description = "Employees, drivers, and attendance" },
            new() { CompanyId = company.Id, Code = "ADMIN", Name = "Administration", Description = "Security, roles, policies, and audit" }
        };
        db.Departments.AddRange(departments);
        await db.SaveChangesAsync();

        var deptByCode = departments.ToDictionary(d => d.Code);

        var permissions = new List<Permission>
        {
            new() { Code = "Dashboard.View", Module = "BI", Description = "View management BI dashboards" },
            new() { Code = "Sales.Manage", Module = "Sales", Description = "Manage customers, quotations, and sales orders" },
            new() { Code = "Operations.Manage", Module = "Operations", Description = "Manage shipments, tracking, and assignments" },
            new() { Code = "Warehouse.Manage", Module = "Warehouse", Description = "Manage warehouses and inventory movements" },
            new() { Code = "Procurement.Manage", Module = "Procurement", Description = "Manage PRs, POs, and vendors" },
            new() { Code = "Finance.Manage", Module = "Finance", Description = "Manage invoices, payments, and expenses" },
            new() { Code = "HR.Manage", Module = "HR", Description = "Manage employees and drivers" },
            new() { Code = "Approvals.Decide", Module = "Approvals", Description = "Approve or reject workflow requests" },
            new() { Code = "Admin.Manage", Module = "Admin", Description = "Manage users, roles, policies, and audit logs" }
        };
        db.Permissions.AddRange(permissions);
        await db.SaveChangesAsync();

        var roles = new List<Role>
        {
            new() { Name = "Admin", Description = "Full system administrator" },
            new() { Name = "Manager", Description = "Executive / Department Manager with approval rights" },
            new() { Name = "SalesRep", Description = "Sales & CRM representative" },
            new() { Name = "OperationsCoordinator", Description = "Operations & dispatch coordinator" },
            new() { Name = "WarehouseStaff", Description = "Warehouse & inventory operator" },
            new() { Name = "ProcurementOfficer", Description = "Procurement & vendor specialist" },
            new() { Name = "FinanceAccountant", Description = "Finance & accounting specialist" },
            new() { Name = "HROfficer", Description = "Human resources officer" }
        };
        db.Roles.AddRange(roles);
        await db.SaveChangesAsync();

        var roleByName = roles.ToDictionary(r => r.Name);
        var permByCode = permissions.ToDictionary(p => p.Code);

        void Grant(string roleName, params string[] permCodes)
        {
            var rId = roleByName[roleName].Id;
            foreach (var code in permCodes)
                db.RolePermissions.Add(new RolePermission { RoleId = rId, PermissionId = permByCode[code].Id });
        }

        Grant("Admin", permissions.Select(p => p.Code).ToArray());
        Grant("Manager", "Dashboard.View", "Approvals.Decide", "Sales.Manage", "Operations.Manage", "Procurement.Manage", "Finance.Manage");
        Grant("SalesRep", "Sales.Manage", "Dashboard.View");
        Grant("OperationsCoordinator", "Operations.Manage", "Warehouse.Manage", "Dashboard.View");
        Grant("WarehouseStaff", "Warehouse.Manage");
        Grant("ProcurementOfficer", "Procurement.Manage");
        Grant("FinanceAccountant", "Finance.Manage", "Dashboard.View");
        Grant("HROfficer", "HR.Manage");
        await db.SaveChangesAsync();

        var defaultHash = hasher.Hash("Password123!");
        var users = new List<User>
        {
            new() { Username = "admin", Email = "admin@globaltrans.com", PasswordHash = defaultHash, FullName = "System Administrator", RoleId = roleByName["Admin"].Id, DepartmentId = deptByCode["ADMIN"].Id },
            new() { Username = "manager", Email = "manager@globaltrans.com", PasswordHash = defaultHash, FullName = "Elena Vance (VP Operations)", RoleId = roleByName["Manager"].Id, DepartmentId = deptByCode["MGMT"].Id },
            new() { Username = "sales", Email = "sales@globaltrans.com", PasswordHash = defaultHash, FullName = "Marcus Chen", RoleId = roleByName["SalesRep"].Id, DepartmentId = deptByCode["SALES"].Id },
            new() { Username = "ops", Email = "ops@globaltrans.com", PasswordHash = defaultHash, FullName = "Sarah Jenkins", RoleId = roleByName["OperationsCoordinator"].Id, DepartmentId = deptByCode["OPS"].Id },
            new() { Username = "warehouse", Email = "warehouse@globaltrans.com", PasswordHash = defaultHash, FullName = "David Morales", RoleId = roleByName["WarehouseStaff"].Id, DepartmentId = deptByCode["WH"].Id },
            new() { Username = "procurement", Email = "procurement@globaltrans.com", PasswordHash = defaultHash, FullName = "Priya Nair", RoleId = roleByName["ProcurementOfficer"].Id, DepartmentId = deptByCode["PROC"].Id },
            new() { Username = "finance", Email = "finance@globaltrans.com", PasswordHash = defaultHash, FullName = "Robert Alverez", RoleId = roleByName["FinanceAccountant"].Id, DepartmentId = deptByCode["FIN"].Id },
            new() { Username = "hr", Email = "hr@globaltrans.com", PasswordHash = defaultHash, FullName = "Claire Bennett", RoleId = roleByName["HROfficer"].Id, DepartmentId = deptByCode["HR"].Id }
        };
        db.Users.AddRange(users);
        await db.SaveChangesAsync();

        // Employees & Drivers
        var emp1 = new Employee { EmployeeCode = "EMP-001", FullName = "Elena Vance", Email = "manager@globaltrans.com", Phone = "+1-201-555-0101", JobTitle = "VP of Operations", DepartmentId = deptByCode["MGMT"].Id, UserId = users[1].Id, HireDate = DateTime.UtcNow.AddYears(-4), BaseSalary = 11500m, AttendanceDaysThisMonth = 22 };
        var emp2 = new Employee { EmployeeCode = "EMP-002", FullName = "Marcus Chen", Email = "sales@globaltrans.com", Phone = "+1-201-555-0102", JobTitle = "Senior Sales Executive", DepartmentId = deptByCode["SALES"].Id, UserId = users[2].Id, HireDate = DateTime.UtcNow.AddYears(-2), BaseSalary = 6800m, AttendanceDaysThisMonth = 21 };
        var emp3 = new Employee { EmployeeCode = "EMP-003", FullName = "Carlos Rivera", Email = "carlos.driver@globaltrans.com", Phone = "+1-201-555-0199", JobTitle = "Lead Fleet Driver", DepartmentId = deptByCode["OPS"].Id, HireDate = DateTime.UtcNow.AddYears(-3), BaseSalary = 5200m, AttendanceDaysThisMonth = 22 };
        var emp4 = new Employee { EmployeeCode = "EMP-004", FullName = "Liam O'Connor", Email = "liam.driver@globaltrans.com", Phone = "+1-201-555-0188", JobTitle = "Regional Freight Driver", DepartmentId = deptByCode["OPS"].Id, HireDate = DateTime.UtcNow.AddYears(-1), BaseSalary = 4800m, AttendanceDaysThisMonth = 20 };
        db.Employees.AddRange(emp1, emp2, emp3, emp4);
        await db.SaveChangesAsync();

        var driver1 = new Driver { EmployeeId = emp3.Id, LicenseNumber = "CDL-NJ-88412", VehicleType = "26ft Box Truck", VehiclePlate = "NJ-TRK-401", Status = DriverStatus.OnTrip };
        var driver2 = new Driver { EmployeeId = emp4.Id, LicenseNumber = "CDL-NY-55109", VehicleType = "53ft Semi-Trailer", VehiclePlate = "NY-FRT-902", Status = DriverStatus.Available };
        db.Drivers.AddRange(driver1, driver2);
        await db.SaveChangesAsync();

        // Approval Policies (Configurable by role & department)
        db.ApprovalPolicies.AddRange(
            new ApprovalPolicy { EntityType = ApprovalEntityType.Quotation, DepartmentId = deptByCode["SALES"].Id, RequiredRoleId = roleByName["Manager"].Id, MinAmountThreshold = 1000m },
            new ApprovalPolicy { EntityType = ApprovalEntityType.PurchaseOrder, DepartmentId = deptByCode["PROC"].Id, RequiredRoleId = roleByName["Manager"].Id, MinAmountThreshold = 500m },
            new ApprovalPolicy { EntityType = ApprovalEntityType.PurchaseRequest, DepartmentId = deptByCode["PROC"].Id, RequiredRoleId = roleByName["Manager"].Id, MinAmountThreshold = 500m }
        );
        await db.SaveChangesAsync();

        // Customers & Contacts
        var cust1 = new Customer { CustomerCode = "CUST-1001", CompanyName = "Apex Electronics Inc.", TaxId = "US-882190", Email = "logistics@apexelectronics.com", Phone = "+1-408-555-0140", BillingAddress = "1200 Silicon Way, San Jose, CA", CreditTerms = "Net 30", CreditLimit = 150000m, ContractSummary = "Annual Master Freight Agreement" };
        var cust2 = new Customer { CustomerCode = "CUST-1002", CompanyName = "Nordic Home Furnishings", TaxId = "US-771234", Email = "supply@nordichome.com", Phone = "+1-312-555-0177", BillingAddress = "800 Lakefront Dr, Chicago, IL", CreditTerms = "Net 15", CreditLimit = 85000m, ContractSummary = "Regional Distribution Contract" };
        db.Customers.AddRange(cust1, cust2);
        await db.SaveChangesAsync();

        db.CustomerContacts.AddRange(
            new CustomerContact { CustomerId = cust1.Id, FullName = "Amanda Brooks", RoleTitle = "Supply Chain Director", Email = "abrooks@apexelectronics.com", Phone = "+1-408-555-0141", IsPrimary = true, LastCommunicationNote = "Requested Q4 express freight rates", LastContactedAt = DateTime.UtcNow.AddDays(-2) },
            new CustomerContact { CustomerId = cust2.Id, FullName = "Henrik Lindqvist", RoleTitle = "Logistics Manager", Email = "hlindqvist@nordichome.com", Phone = "+1-312-555-0178", IsPrimary = true, LastCommunicationNote = "Confirmed Chicago hub delivery window", LastContactedAt = DateTime.UtcNow.AddDays(-5) }
        );

        // Vendors & Contracts
        var vendor1 = new Vendor { VendorCode = "VEND-2001", Name = "FedEx Freight Partner", VendorType = VendorType.Carrier, ContactEmail = "dispatch@fedex-partner.example", ContactPhone = "+1-800-555-3339", ServiceRegions = "US Nationwide", BaseRatePerKg = 1.85m, PerformanceScore = 96.5m };
        var vendor2 = new Vendor { VendorCode = "VEND-2002", Name = "DHL Global Forwarding", VendorType = VendorType.Carrier, ContactEmail = "cargo@dhl-partner.example", ContactPhone = "+1-800-555-4455", ServiceRegions = "US & International", BaseRatePerKg = 2.10m, PerformanceScore = 94.0m };
        db.Vendors.AddRange(vendor1, vendor2);
        await db.SaveChangesAsync();

        db.VendorContracts.Add(new VendorContract { VendorId = vendor1.Id, ContractNumber = "VC-2026-01", StartDate = DateTime.UtcNow.AddMonths(-3), EndDate = DateTime.UtcNow.AddMonths(9), AgreedRatePerShipment = 950m, SlaTerms = "98% On-Time Delivery SLA" });

        // Warehouses & Inventory
        var wh1 = new Warehouse { Code = "WH-EWR", Name = "Newark East Coast Hub", City = "Newark, NJ", Address = "450 Harbor Blvd, Newark, NJ", CapacityUnits = 10000, UsedUnits = 4200 };
        var wh2 = new Warehouse { Code = "WH-ORD", Name = "Chicago Midwest Hub", City = "Chicago, IL", Address = "900 Freight Pkwy, Chicago, IL", CapacityUnits = 8000, UsedUnits = 3100 };
        db.Warehouses.AddRange(wh1, wh2);
        await db.SaveChangesAsync();

        var item1 = new InventoryItem { WarehouseId = wh1.Id, Sku = "PKG-PALLET-STD", Name = "Standard Euro Pallet & Shrink Wrap", Category = "Packaging", QuantityOnHand = 500, ReservedQuantity = 40, ReorderLevel = 100, UnitValue = 18.50m };
        var item2 = new InventoryItem { WarehouseId = wh1.Id, Sku = "CRATE-HVY-01", Name = "Reinforced Electronics Crate", Category = "Packaging", QuantityOnHand = 180, ReservedQuantity = 15, ReorderLevel = 30, UnitValue = 65.00m };
        db.InventoryItems.AddRange(item1, item2);
        await db.SaveChangesAsync();

        // Sample Completed End-to-End Workflow (for realistic BI dashboard out-of-the-box)
        var q1 = new Quotation { QuotationNumber = "QT-2026-0001", CustomerId = cust1.Id, OriginCity = "Newark, NJ", DestinationCity = "San Jose, CA", CargoDescription = "Server Racks & Network Switches", WeightKg = 1200m, QuotedAmount = 4800m, ValidUntil = DateTime.UtcNow.AddDays(30), Status = QuotationStatus.ConvertedToOrder, SalesRepUserId = users[2].Id };
        var q2 = new Quotation { QuotationNumber = "QT-2026-0002", CustomerId = cust2.Id, OriginCity = "Newark, NJ", DestinationCity = "Chicago, IL", CargoDescription = "Modular Office Desks", WeightKg = 850m, QuotedAmount = 2600m, ValidUntil = DateTime.UtcNow.AddDays(30), Status = QuotationStatus.ConvertedToOrder, SalesRepUserId = users[2].Id };
        db.Quotations.AddRange(q1, q2);
        await db.SaveChangesAsync();

        var so1 = new SalesOrder { OrderNumber = "SO-2026-0001", QuotationId = q1.Id, CustomerId = cust1.Id, OriginCity = q1.OriginCity, DestinationCity = q1.DestinationCity, CargoDescription = q1.CargoDescription, WeightKg = q1.WeightKg, TotalAmount = q1.QuotedAmount, OrderDate = DateTime.UtcNow.AddDays(-10), RequestedDeliveryDate = DateTime.UtcNow.AddDays(-3), Status = SalesOrderStatus.Completed };
        var so2 = new SalesOrder { OrderNumber = "SO-2026-0002", QuotationId = q2.Id, CustomerId = cust2.Id, OriginCity = q2.OriginCity, DestinationCity = q2.DestinationCity, CargoDescription = q2.CargoDescription, WeightKg = q2.WeightKg, TotalAmount = q2.QuotedAmount, OrderDate = DateTime.UtcNow.AddDays(-2), RequestedDeliveryDate = DateTime.UtcNow.AddDays(2), Status = SalesOrderStatus.InProgress };
        db.SalesOrders.AddRange(so1, so2);
        await db.SaveChangesAsync();

        var sh1 = new Shipment { TrackingNumber = "SHP-2026-0001", SalesOrderId = so1.Id, CustomerId = cust1.Id, WarehouseId = wh1.Id, OriginCity = so1.OriginCity, DestinationCity = so1.DestinationCity, WeightKg = so1.WeightKg, RequiresExternalCarrier = true, Status = ShipmentStatus.Delivered, ScheduledPickupDate = DateTime.UtcNow.AddDays(-9), DispatchedAt = DateTime.UtcNow.AddDays(-9), EstimatedDeliveryDate = DateTime.UtcNow.AddDays(-4), ActualDeliveryDate = DateTime.UtcNow.AddDays(-4), DeliveryConfirmationNote = "Signed by A. Brooks", ExternalCarrierName = "FedEx Freight (Simulated)", ExternalCarrierRef = "FDX-99102A" };
        var sh2 = new Shipment { TrackingNumber = "SHP-2026-0002", SalesOrderId = so2.Id, CustomerId = cust2.Id, WarehouseId = wh1.Id, OriginCity = so2.OriginCity, DestinationCity = so2.DestinationCity, WeightKg = so2.WeightKg, RequiresExternalCarrier = false, Status = ShipmentStatus.InTransit, ScheduledPickupDate = DateTime.UtcNow.AddDays(-1), DispatchedAt = DateTime.UtcNow.AddDays(-1), EstimatedDeliveryDate = DateTime.UtcNow.AddDays(2) };
        db.Shipments.AddRange(sh1, sh2);
        await db.SaveChangesAsync();

        db.ShipmentAssignments.AddRange(
            new ShipmentAssignment { ShipmentId = sh1.Id, VendorId = vendor1.Id, AssignmentNotes = "External linehaul via FedEx Freight" },
            new ShipmentAssignment { ShipmentId = sh2.Id, DriverId = driver1.Id, AssignmentNotes = "Company fleet dispatch" }
        );

        db.ShipmentTrackings.AddRange(
            new ShipmentTracking { ShipmentId = sh1.Id, Status = ShipmentStatus.Created, Location = "Newark, NJ", Notes = "Shipment created from SO-2026-0001", RecordedAt = DateTime.UtcNow.AddDays(-10) },
            new ShipmentTracking { ShipmentId = sh1.Id, Status = ShipmentStatus.Dispatched, Location = "Newark Hub", Notes = "Dispatched from WH-EWR", RecordedAt = DateTime.UtcNow.AddDays(-9) },
            new ShipmentTracking { ShipmentId = sh1.Id, Status = ShipmentStatus.Delivered, Location = "San Jose, CA", Notes = "Delivered and signed", RecordedAt = DateTime.UtcNow.AddDays(-4) },
            new ShipmentTracking { ShipmentId = sh2.Id, Status = ShipmentStatus.Created, Location = "Newark, NJ", Notes = "Shipment created from SO-2026-0002", RecordedAt = DateTime.UtcNow.AddDays(-2) },
            new ShipmentTracking { ShipmentId = sh2.Id, Status = ShipmentStatus.InTransit, Location = "Cleveland, OH", Notes = "En route to Chicago", RecordedAt = DateTime.UtcNow.AddHours(-6) }
        );

        var po1 = new PurchaseOrder { PoNumber = "PO-2026-0001", VendorId = vendor1.Id, ShipmentId = sh1.Id, Description = "Carrier freight for SHP-2026-0001", TotalAmount = 2200m, Status = PurchaseOrderStatus.Fulfilled, OrderDate = DateTime.UtcNow.AddDays(-9) };
        db.PurchaseOrders.Add(po1);
        await db.SaveChangesAsync();

        var vInv1 = new VendorInvoice { InvoiceNumber = "VINV-2026-0001", VendorId = vendor1.Id, PurchaseOrderId = po1.Id, Amount = 2200m, PaidAmount = 2200m, InvoiceDate = DateTime.UtcNow.AddDays(-4), DueDate = DateTime.UtcNow.AddDays(26), Status = InvoiceStatus.Paid };
        db.VendorInvoices.Add(vInv1);

        var cInv1 = new CustomerInvoice { InvoiceNumber = "INV-2026-0001", CustomerId = cust1.Id, ShipmentId = sh1.Id, SubTotal = 4800m, TaxAmount = 384m, TotalAmount = 5184m, PaidAmount = 5184m, IssuedDate = DateTime.UtcNow.AddDays(-4), DueDate = DateTime.UtcNow.AddDays(26), Status = InvoiceStatus.Paid };
        db.CustomerInvoices.Add(cInv1);
        await db.SaveChangesAsync();

        db.Payments.AddRange(
            new Payment { PaymentReference = "PAY-REC-001", PaymentType = PaymentType.CustomerReceipt, PaymentMethod = PaymentMethod.BankTransfer, CustomerInvoiceId = cInv1.Id, Amount = 5184m, PaymentDate = DateTime.UtcNow.AddDays(-2), Notes = "Full settlement for INV-2026-0001" },
            new Payment { PaymentReference = "PAY-VND-001", PaymentType = PaymentType.VendorDisbursement, PaymentMethod = PaymentMethod.BankTransfer, VendorInvoiceId = vInv1.Id, Amount = 2200m, PaymentDate = DateTime.UtcNow.AddDays(-1), Notes = "Carrier settlement for PO-2026-0001" }
        );

        db.Expenses.AddRange(
            new Expense { ExpenseNumber = "EXP-2026-0001", ShipmentId = sh1.Id, VendorId = vendor1.Id, DepartmentId = deptByCode["OPS"].Id, Category = "CarrierCost", Description = "FedEx linehaul freight", Amount = 2200m, ExpenseDate = DateTime.UtcNow.AddDays(-4) },
            new Expense { ExpenseNumber = "EXP-2026-0002", ShipmentId = sh2.Id, DepartmentId = deptByCode["OPS"].Id, Category = "Fuel", Description = "Fleet diesel Newark -> Chicago", Amount = 420m, ExpenseDate = DateTime.UtcNow.AddDays(-1) }
        );

        db.Notifications.Add(new Notification
        {
            TargetDepartmentId = deptByCode["MGMT"].Id,
            Type = NotificationType.Info,
            Title = "Welcome to GlobalTrans ShipmentERP",
            Message = "Initial seed data loaded: 2 customers, 2 shipments, and live BI metrics are ready.",
            IsRead = false
        });

        db.AuditLogs.Add(new AuditLog
        {
            Username = "system",
            Department = "Administration",
            Action = "SeedDatabase",
            EntityName = "System",
            EntityId = "0",
            Details = "Initialized database with baseline departments, roles, master data, and sample shipment lifecycle."
        });

        await db.SaveChangesAsync();
    }
}
