using BillingERP.Core.Entities;
using BillingERP.Core.Enums;

namespace BillingERP.Core.Interfaces;

public interface IInventoryService
{
    Task<decimal> GetStockAsync(Guid productId, Guid? warehouseId = null);
    Task AdjustStockAsync(Guid productId, decimal quantity, StockMovementType type, string? reference = null, Guid? warehouseId = null);
    Task<IReadOnlyList<StockMovement>> GetMovementsAsync(Guid productId, DateTime? from = null, DateTime? to = null);
    Task<IReadOnlyList<WarehouseStock>> GetWarehouseStockAsync(Guid warehouseId, int page = 1, int pageSize = 50);
    Task TransferStockAsync(StockTransfer transfer);
    Task<IReadOnlyList<Product>> GetLowStockProductsAsync(Guid? warehouseId = null);
    Task<IReadOnlyList<Product>> GetExpiringProductsAsync(int daysThreshold = 30, Guid? warehouseId = null);
    Task<StockValuationReport> GetStockValuationAsync(Guid? warehouseId = null);
}

public interface IWarehouseService
{
    Task<IReadOnlyList<Warehouse>> GetAllAsync();
    Task<Warehouse?> GetByIdAsync(Guid id);
    Task<Warehouse> CreateAsync(Warehouse warehouse);
    Task UpdateAsync(Warehouse warehouse);
    Task DeleteAsync(Guid id);
    Task<Warehouse?> GetDefaultAsync();
}

public interface IExpenseService
{
    Task<Expense> CreateAsync(Expense expense);
    Task<Expense?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<Expense>> GetAllAsync(DateTime? from, DateTime? to, ExpenseCategory? category = null, int page = 1, int pageSize = 50);
    Task UpdateAsync(Expense expense);
    Task DeleteAsync(Guid id);
    Task<decimal> GetTotalExpensesAsync(DateTime from, DateTime to, ExpenseCategory? category = null);
    Task<string> GenerateExpenseNumberAsync();
    Task<Dictionary<ExpenseCategory, decimal>> GetExpenseByCategoryAsync(DateTime from, DateTime to);
}

public interface IAccountingService
{
    Task AddLedgerEntryAsync(LedgerEntry entry);
    Task<IReadOnlyList<LedgerEntry>> GetLedgerAsync(string accountName, DateTime? from, DateTime? to);
    Task<TaxSummary> GetTaxSummaryAsync(int month, int year);
    Task<ProfitLossReport> GetProfitLossAsync(DateTime from, DateTime to);
    Task<BalanceSheetReport> GetBalanceSheetAsync(DateTime asOfDate);
    Task<CashFlowReport> GetCashFlowAsync(DateTime from, DateTime to);
    Task<DayBookReport> GetDayBookAsync(DateTime date);
}

public class StockValuationReport
{
    public decimal TotalCostValue { get; set; }
    public decimal TotalSellingValue { get; set; }
    public decimal PotentialProfit { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public List<StockValuationItem> Items { get; set; } = new();
}

public class StockValuationItem
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal Stock { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal CostValue { get; set; }
    public decimal SellingValue { get; set; }
}

public class ProfitLossReport
{
    public decimal TotalRevenue { get; set; }
    public decimal CostOfGoods { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetProfit { get; set; }
    public decimal TaxCollected { get; set; }
    public decimal TaxPaid { get; set; }
    public Dictionary<string, decimal> RevenueBreakdown { get; set; } = new();
    public Dictionary<string, decimal> ExpenseBreakdown { get; set; } = new();
}

public class BalanceSheetReport
{
    public decimal TotalAssets { get; set; }
    public decimal TotalLiabilities { get; set; }
    public decimal Equity { get; set; }
    public decimal CashInHand { get; set; }
    public decimal AccountsReceivable { get; set; }
    public decimal InventoryValue { get; set; }
    public decimal AccountsPayable { get; set; }
}

public class CashFlowReport
{
    public decimal OpeningBalance { get; set; }
    public decimal TotalInflow { get; set; }
    public decimal TotalOutflow { get; set; }
    public decimal ClosingBalance { get; set; }
    public List<CashFlowEntry> Entries { get; set; } = new();
}

public class CashFlowEntry
{
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Inflow { get; set; }
    public decimal Outflow { get; set; }
    public decimal Balance { get; set; }
    public string? Reference { get; set; }
}

public class DayBookReport
{
    public DateTime Date { get; set; }
    public decimal OpeningCash { get; set; }
    public decimal TotalSales { get; set; }
    public decimal TotalPurchases { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalPaymentsReceived { get; set; }
    public decimal TotalPaymentsMade { get; set; }
    public decimal ClosingCash { get; set; }
    public int TransactionCount { get; set; }
    public List<LedgerEntry> Entries { get; set; } = new();
}
