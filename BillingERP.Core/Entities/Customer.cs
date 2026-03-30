using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class Customer : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? GSTIN { get; set; }
    public string? PAN { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public string? Country { get; set; } = "India";

    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public int PaymentTermDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;
    public string? CustomerGroup { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Notes { get; set; }

    public int LoyaltyPoints { get; set; }
    public LoyaltyTier LoyaltyTier { get; set; } = LoyaltyTier.Bronze;
    public DateTime? LoyaltyEnrolledDate { get; set; }

    public string? ShippingAddress { get; set; }
    public string? BillingAddress { get; set; }

    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<SalesOrder> Orders { get; set; } = new List<SalesOrder>();
}
