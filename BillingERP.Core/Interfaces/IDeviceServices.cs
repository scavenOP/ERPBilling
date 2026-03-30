namespace BillingERP.Core.Interfaces;

public interface IBarcodeService
{
    string GenerateBarcode(string data, Enums.BarcodeFormat format = Enums.BarcodeFormat.Code128);
    string? DecodeBarcode(byte[] imageBytes);
    string GenerateEAN13();
    bool ValidateEAN13(string barcode);
    string GenerateQRCode(string data);
    string GenerateUPIQRCode(string upiId, string payeeName, decimal amount, string? transactionNote = null);
}

public interface IPrintService
{
    Task<bool> PrintReceiptAsync(string printData, string? printerName = null);
    Task<bool> PrintInvoiceAsync(Guid invoiceId, Enums.PrintTemplate template = Enums.PrintTemplate.Thermal80mm);
    Task<bool> PrintBarcodeLabelsAsync(IEnumerable<BarcodeLabelData> labels, string? printerName = null);
    Task<IReadOnlyList<string>> GetAvailablePrintersAsync();
    Task<string?> GetDefaultPrinterAsync();
    Task SetDefaultPrinterAsync(string printerName);
    Task<bool> TestPrintAsync(string? printerName = null);
}

public class BarcodeLabelData
{
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? MRP { get; set; }
    public int Copies { get; set; } = 1;
}

public interface IReportService
{
    Task<SalesSummary> GetSalesSummaryAsync(DateTime from, DateTime to);
    Task<byte[]> ExportSalesReportAsync(DateTime from, DateTime to, string format = "pdf");
    Task<byte[]> ExportStockReportAsync(string format = "pdf");
    Task<byte[]> ExportGSTReportAsync(int month, int year, string format = "pdf");
    Task<byte[]> ExportCustomerReportAsync(string format = "pdf");
    Task<byte[]> ExportProfitLossAsync(DateTime from, DateTime to, string format = "pdf");
    Task<DashboardData> GetDashboardDataAsync();
}

public class DashboardData
{
    public decimal TodaySales { get; set; }
    public decimal TodayProfit { get; set; }
    public int TodayTransactions { get; set; }
    public decimal MonthSales { get; set; }
    public decimal MonthProfit { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockCount { get; set; }
    public int TotalCustomers { get; set; }
    public decimal OutstandingReceivables { get; set; }
    public decimal OutstandingPayables { get; set; }
    public List<decimal> Last7DaysSales { get; set; } = new();
    public List<decimal> Last7DaysProfit { get; set; } = new();
    public List<string> Last7DaysLabels { get; set; } = new();
    public Dictionary<string, decimal> PaymentMethodBreakdown { get; set; } = new();
    public List<TopSellingProduct> TopSellingProducts { get; set; } = new();
    public int ExpiringProductsCount { get; set; }
    public int PendingPurchaseOrders { get; set; }
}
