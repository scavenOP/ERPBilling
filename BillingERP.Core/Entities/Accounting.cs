using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class Expense : BaseEntity
{
    public string ExpenseNumber { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public ExpenseCategory Category { get; set; }
    public string? CustomCategory { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? ReferenceNumber { get; set; }
    public string? VendorName { get; set; }
    public string? Notes { get; set; }
    public string? AttachmentPath { get; set; }
    public bool IsRecurring { get; set; }
    public string? RecurrencePattern { get; set; }
    public Guid? ApprovedBy { get; set; }
}

public class LedgerEntry : BaseEntity
{
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string AccountName { get; set; } = string.Empty;
    public string? AccountCode { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public int FinancialYear { get; set; }
}

public class TaxSummary : BaseEntity
{
    public int Month { get; set; }
    public int Year { get; set; }
    public TaxType TaxType { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CGSTCollected { get; set; }
    public decimal SGSTCollected { get; set; }
    public decimal IGSTCollected { get; set; }
    public decimal CessCollected { get; set; }
    public decimal TotalTaxCollected { get; set; }
    public decimal CGSTPaid { get; set; }
    public decimal SGSTPaid { get; set; }
    public decimal IGSTPaid { get; set; }
    public decimal CessPaid { get; set; }
    public decimal TotalTaxPaid { get; set; }
    public decimal NetTaxPayable { get; set; }
    public bool IsFinalized { get; set; }
}
