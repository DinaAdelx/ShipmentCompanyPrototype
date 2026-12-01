namespace ShipmentERP.Domain.Enums;

public enum QuotationStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    ConvertedToOrder = 4,
    Expired = 5
}

public enum SalesOrderStatus
{
    Confirmed = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}

public enum ShipmentStatus
{
    Created = 0,
    WarehouseChecked = 1,
    CarrierAssigned = 2,
    Dispatched = 3,
    InTransit = 4,
    OutForDelivery = 5,
    Delivered = 6,
    Delayed = 7,
    Exception = 8,
    Cancelled = 9
}

public enum InventoryMovementType
{
    Inbound = 0,
    Outbound = 1,
    Transfer = 2,
    Damaged = 3,
    Adjustment = 4
}

public enum PurchaseRequestStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Ordered = 4
}

public enum PurchaseOrderStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    SentToVendor = 4,
    Fulfilled = 5,
    Cancelled = 6
}

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Cancelled = 5
}

public enum PaymentType
{
    CustomerReceipt = 0,
    VendorDisbursement = 1
}

public enum PaymentMethod
{
    BankTransfer = 0,
    CreditCard = 1,
    Check = 2,
    Cash = 3,
    OnlineGateway = 4
}

public enum ApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3
}

public enum ApprovalEntityType
{
    Quotation = 0,
    PurchaseRequest = 1,
    PurchaseOrder = 2,
    Expense = 3
}

public enum VendorType
{
    Carrier = 0,
    WarehousePartner = 1,
    CustomsBroker = 2,
    FuelSupplier = 3,
    GeneralSupplier = 4
}

public enum DriverStatus
{
    Available = 0,
    OnTrip = 1,
    OffDuty = 2,
    Suspended = 3
}

public enum NotificationType
{
    Info = 0,
    WorkflowUpdate = 1,
    ApprovalRequired = 2,
    ShipmentAlert = 3,
    DelayException = 4,
    FinanceAlert = 5
}
