using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class StoreProfile : BaseEntity
{
    public string StoreName { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public StoreType StoreType { get; set; } = StoreType.General;
    public string? GSTIN { get; set; }
    public string? PAN { get; set; }
    public string? CIN { get; set; }
    public string? FSSAILicense { get; set; }
    public string? DrugLicense { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? LogoPath { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string CurrencySymbol { get; set; } = "₹";
    public string? TermsAndConditions { get; set; }
    public string? FooterMessage { get; set; }
    public PrintTemplate DefaultPrintTemplate { get; set; } = PrintTemplate.Thermal80mm;
    public int FinancialYearStartMonth { get; set; } = 4;
    public string InvoicePrefix { get; set; } = "INV";
    public long NextInvoiceNumber { get; set; } = 1;
    public string? UPIId { get; set; }
    public string? UPIQrCodePath { get; set; }
    public bool EnableGST { get; set; } = true;
    public bool EnableMultipleWarehouses { get; set; }
    public bool EnableLoyaltyProgram { get; set; }
    public bool EnableCloudSync { get; set; }
    public string? CloudTenantId { get; set; }

    // Payment Gateway
    public string? RazorpayKeyId { get; set; }
    public string? RazorpayKeySecret { get; set; }
    public string? RazorpayMerchantName { get; set; }
    public string RazorpayThemeColor { get; set; } = "#1261a0";
}
