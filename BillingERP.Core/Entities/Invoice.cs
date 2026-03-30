using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class Invoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public Guid? SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerGSTIN { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerPhone { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public bool IsGSTInvoice { get; set; } = true;
    public string? EWayBillNumber { get; set; }
    public string? IRN { get; set; }
    public string? QRCodeData { get; set; }

    public decimal SubTotal { get; set; }
    public decimal CGSTTotal { get; set; }
    public decimal SGSTTotal { get; set; }
    public decimal IGSTTotal { get; set; }
    public decimal CessTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal RoundOff { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal DueAmount { get; set; }

    public string? AmountInWords { get; set; }
    public string? Notes { get; set; }
    public string? TermsAndConditions { get; set; }
    public PrintTemplate PrintTemplate { get; set; } = PrintTemplate.Thermal80mm;

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class InvoiceItem : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string ProductName { get; set; } = string.Empty;
    public string? HSNCode { get; set; }
    public string? SKU { get; set; }
    public string? Description { get; set; }

    public decimal Quantity { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }

    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal DiscountAmount { get; set; }

    public decimal TaxableAmount { get; set; }
    public TaxType TaxType { get; set; }
    public decimal TaxRate { get; set; }
    public decimal CGSTRate { get; set; }
    public decimal CGSTAmount { get; set; }
    public decimal SGSTRate { get; set; }
    public decimal SGSTAmount { get; set; }
    public decimal IGSTRate { get; set; }
    public decimal IGSTAmount { get; set; }
    public decimal CessRate { get; set; }
    public decimal CessAmount { get; set; }
    public decimal TotalTax { get; set; }
    public decimal LineTotal { get; set; }
    public int SortOrder { get; set; }
}
