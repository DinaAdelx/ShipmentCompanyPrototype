using Microsoft.EntityFrameworkCore;
using ShipmentERP.Domain.Entities;

namespace ShipmentERP.Application.Common;

public interface IApplicationDbContext
{
    DbSet<Company> Companies { get; }
    DbSet<Department> Departments { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<User> Users { get; }
    DbSet<Employee> Employees { get; }
    DbSet<Driver> Drivers { get; }
    DbSet<Customer> Customers { get; }
    DbSet<CustomerContact> CustomerContacts { get; }
    DbSet<Quotation> Quotations { get; }
    DbSet<SalesOrder> SalesOrders { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<InventoryItem> InventoryItems { get; }
    DbSet<InventoryMovement> InventoryMovements { get; }
    DbSet<Shipment> Shipments { get; }
    DbSet<ShipmentTracking> ShipmentTrackings { get; }
    DbSet<ShipmentAssignment> ShipmentAssignments { get; }
    DbSet<Vendor> Vendors { get; }
    DbSet<VendorContract> VendorContracts { get; }
    DbSet<PurchaseRequest> PurchaseRequests { get; }
    DbSet<PurchaseOrder> PurchaseOrders { get; }
    DbSet<VendorInvoice> VendorInvoices { get; }
    DbSet<CustomerInvoice> CustomerInvoices { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Expense> Expenses { get; }
    DbSet<ApprovalPolicy> ApprovalPolicies { get; }
    DbSet<ApprovalRequest> ApprovalRequests { get; }
    DbSet<ApprovalHistory> ApprovalHistories { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUserService
{
    int? UserId { get; }
    string Username { get; }
    string Role { get; }
    string Department { get; }
    int? DepartmentId { get; }
    bool IsAuthenticated { get; }
}

public interface IJwtTokenService
{
    string GenerateToken(User user, IEnumerable<string> permissions);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IRealtimeNotificationService
{
    Task BroadcastAsync(Notification notification, CancellationToken ct = default);
}

// External Integration Adapters (Part 8 & ERP-15)
public record CarrierBookingRequest(string TrackingNumber, string OriginCity, string DestinationCity, decimal WeightKg);
public record CarrierBookingResult(bool Success, string CarrierName, string ExternalReference, string EstimatedTransitNote);
public record CarrierTrackingUpdate(string ExternalReference, string Status, string Location, DateTime Timestamp);

public interface ICarrierApiAdapter
{
    string ProviderCode { get; }
    string ProviderName { get; }
    Task<CarrierBookingResult> BookShipmentAsync(CarrierBookingRequest request, CancellationToken ct = default);
    Task<CarrierTrackingUpdate> GetTrackingAsync(string externalReference, CancellationToken ct = default);
}

public interface IEmailNotificationAdapter
{
    Task<bool> SendEmailAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}

public record PaymentGatewayRequest(string InvoiceNumber, decimal Amount, string Currency, string Method);
public record PaymentGatewayResult(bool Success, string TransactionId, string Message);

public interface IPaymentGatewayAdapter
{
    Task<PaymentGatewayResult> ChargeAsync(PaymentGatewayRequest request, CancellationToken ct = default);
}
