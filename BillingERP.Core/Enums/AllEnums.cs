namespace BillingERP.Core.Enums;

public enum PaymentMethod
{
    Cash = 0,
    UPI = 1,
    CreditCard = 2,
    DebitCard = 3,
    NetBanking = 4,
    Wallet = 5,
    Cheque = 6,
    BankTransfer = 7,
    Credit = 8,
    Split = 9
}

public enum PaymentStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Refunded = 3,
    PartiallyPaid = 4,
    Cancelled = 5
}

public enum OrderStatus
{
    Draft = 0,
    Confirmed = 1,
    Processing = 2,
    ReadyForPickup = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    Returned = 7,
    OnHold = 8
}

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    Sent = 2,
    Paid = 3,
    PartiallyPaid = 4,
    Overdue = 5,
    Cancelled = 6,
    Void = 7
}

public enum DiscountType
{
    None = 0,
    Percentage = 1,
    FixedAmount = 2,
    BuyOneGetOne = 3,
    BulkDiscount = 4
}

public enum TaxType
{
    None = 0,
    GST = 1,
    CGST = 2,
    SGST = 3,
    IGST = 4,
    CESS = 5,
    VAT = 6,
    ServiceTax = 7,
    Custom = 8
}

public enum StockMovementType
{
    Purchase = 0,
    Sale = 1,
    Return = 2,
    Adjustment = 3,
    Transfer = 4,
    Damage = 5,
    Expired = 6,
    Opening = 7
}

public enum UserRole
{
    SuperAdmin = 0,
    Admin = 1,
    Manager = 2,
    Cashier = 3,
    StockKeeper = 4,
    Accountant = 5,
    Viewer = 6
}

public enum SubscriptionPlan
{
    Free = 0,
    Basic = 1,
    Professional = 2,
    Enterprise = 3,
    Unlimited = 4
}

public enum SubscriptionStatus
{
    Active = 0,
    Expired = 1,
    Cancelled = 2,
    Suspended = 3,
    Trial = 4
}

public enum SyncStatus
{
    Pending = 0,
    Synced = 1,
    Failed = 2,
    Conflict = 3
}

public enum StoreType
{
    Retail = 0,
    Wholesale = 1,
    Restaurant = 2,
    Pharmacy = 3,
    Grocery = 4,
    Electronics = 5,
    Clothing = 6,
    Hardware = 7,
    Bookstore = 8,
    Bakery = 9,
    Salon = 10,
    AutoParts = 11,
    Jewellery = 12,
    General = 13,
    Custom = 14
}

public enum PurchaseOrderStatus
{
    Draft = 0,
    Sent = 1,
    Acknowledged = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}

public enum ExpenseCategory
{
    Rent = 0,
    Salary = 1,
    Utilities = 2,
    Transport = 3,
    Marketing = 4,
    Maintenance = 5,
    Insurance = 6,
    Taxes = 7,
    Supplies = 8,
    Miscellaneous = 9
}

public enum LoyaltyTier
{
    Bronze = 0,
    Silver = 1,
    Gold = 2,
    Platinum = 3,
    Diamond = 4
}

public enum PrintTemplate
{
    Thermal58mm = 0,
    Thermal80mm = 1,
    A4Full = 2,
    A5Half = 3,
    Custom = 4
}

public enum BarcodeFormat
{
    EAN13 = 0,
    EAN8 = 1,
    UPC_A = 2,
    UPC_E = 3,
    Code128 = 4,
    Code39 = 5,
    QRCode = 6,
    DataMatrix = 7,
    Custom = 8
}
