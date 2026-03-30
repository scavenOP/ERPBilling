using BillingERP.Core.Entities;
using BillingERP.Core.Enums;

namespace BillingERP.Core.Interfaces;

public interface ISalesService
{
    Task<SalesOrder> CreateSaleAsync(SalesOrder order);
    Task<SalesOrder?> GetSaleByIdAsync(Guid id);
    Task<SalesOrder?> GetSaleByNumberAsync(string orderNumber);
    Task<IReadOnlyList<SalesOrder>> GetSalesAsync(DateTime? from, DateTime? to, int page = 1, int pageSize = 50);
    Task<IReadOnlyList<SalesOrder>> GetSalesByCustomerAsync(Guid customerId, int page = 1, int pageSize = 50);
    Task<SalesOrder> UpdateSaleAsync(SalesOrder order);
    Task CancelSaleAsync(Guid id, string reason);
    Task<SalesOrder> ProcessReturnAsync(Guid orderId, List<SalesOrderItem> returnItems, string reason);
    Task<string> GenerateOrderNumberAsync();
    Task<SalesSummary> GetSalesSummaryAsync(DateTime from, DateTime to);
    Task<IReadOnlyList<SalesOrder>> GetPendingOrdersAsync();
    Task HoldOrderAsync(Guid id);
    Task ResumeOrderAsync(Guid id);
}

public interface IInvoiceService
{
    Task<Invoice> GenerateFromSaleAsync(Guid salesOrderId);
    Task<Invoice?> GetByIdAsync(Guid id);
    Task<Invoice?> GetByNumberAsync(string invoiceNumber);
    Task<IReadOnlyList<Invoice>> GetInvoicesAsync(DateTime? from, DateTime? to, InvoiceStatus? status = null, int page = 1, int pageSize = 50);
    Task<Invoice> UpdateAsync(Invoice invoice);
    Task CancelInvoiceAsync(Guid id, string reason);
    Task<string> GenerateInvoiceNumberAsync();
    Task MarkAsPaidAsync(Guid id);
    Task<byte[]> GeneratePdfAsync(Guid id);
    Task<string> GenerateThermalPrintDataAsync(Guid id);
    Task<Invoice> CreateCreditNoteAsync(Guid originalInvoiceId, List<InvoiceItem> returnItems, string reason);
}

public class SalesSummary
{
    public decimal TotalSales { get; set; }
    public decimal TotalCost { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalDiscount { get; set; }
    public int TotalTransactions { get; set; }
    public decimal AverageOrderValue { get; set; }
    public decimal CashSales { get; set; }
    public decimal UPISales { get; set; }
    public decimal CardSales { get; set; }
    public decimal CreditSales { get; set; }
    public Dictionary<string, decimal> SalesByCategory { get; set; } = new();
    public Dictionary<string, decimal> SalesByHour { get; set; } = new();
    public List<TopSellingProduct> TopProducts { get; set; } = new();
}

public class TopSellingProduct
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantitySold { get; set; }
    public decimal Revenue { get; set; }
    public decimal Profit { get; set; }
}
