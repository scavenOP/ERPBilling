using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class ExpenseService : IExpenseService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<ExpenseService> _logger;

    public ExpenseService(IUnitOfWork uow, ILogger<ExpenseService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Expense> CreateAsync(Expense expense)
    {
        if (string.IsNullOrWhiteSpace(expense.ExpenseNumber))
            expense.ExpenseNumber = await GenerateExpenseNumberAsync();

        expense.TotalAmount = expense.Amount + expense.TaxAmount;
        await _uow.Repository<Expense>().AddAsync(expense);
        await _uow.SaveChangesAsync();
        return expense;
    }

    public async Task<Expense?> GetByIdAsync(Guid id) => await _uow.Repository<Expense>().GetByIdAsync(id);

    public async Task<IReadOnlyList<Expense>> GetAllAsync(DateTime? from, DateTime? to, ExpenseCategory? category = null, int page = 1, int pageSize = 50)
    {
        return await _uow.Repository<Expense>().GetPagedAsync(page, pageSize,
            e => (!from.HasValue || e.ExpenseDate >= from.Value) &&
                 (!to.HasValue || e.ExpenseDate <= to.Value) &&
                 (!category.HasValue || e.Category == category.Value),
            e => e.ExpenseDate, descending: true);
    }

    public async Task UpdateAsync(Expense expense)
    {
        expense.TotalAmount = expense.Amount + expense.TaxAmount;
        await _uow.Repository<Expense>().UpdateAsync(expense);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Expense>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }

    public async Task<decimal> GetTotalExpensesAsync(DateTime from, DateTime to, ExpenseCategory? category = null)
    {
        return await _uow.Repository<Expense>().SumAsync(
            e => e.ExpenseDate >= from && e.ExpenseDate <= to &&
                 (!category.HasValue || e.Category == category.Value),
            e => e.TotalAmount);
    }

    public async Task<string> GenerateExpenseNumberAsync()
    {
        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await _uow.Repository<Expense>().CountAsync(
            e => e.ExpenseDate.Date == DateTime.UtcNow.Date);
        return $"EXP-{today}-{(count + 1):D4}";
    }

    public async Task<Dictionary<ExpenseCategory, decimal>> GetExpenseByCategoryAsync(DateTime from, DateTime to)
    {
        var expenses = await _uow.Repository<Expense>().GetAsync(
            e => e.ExpenseDate >= from && e.ExpenseDate <= to);
        return expenses.GroupBy(e => e.Category)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.TotalAmount));
    }
}

public class AccountingService : IAccountingService
{
    private readonly IUnitOfWork _uow;
    private readonly IExpenseService _expenseService;

    public AccountingService(IUnitOfWork uow, IExpenseService expenseService)
    {
        _uow = uow;
        _expenseService = expenseService;
    }

    public async Task AddLedgerEntryAsync(LedgerEntry entry)
    {
        var lastEntry = await _uow.Repository<LedgerEntry>().FirstOrDefaultAsync(
            l => l.AccountName == entry.AccountName);
        entry.Balance = (lastEntry?.Balance ?? 0) + entry.Debit - entry.Credit;
        entry.FinancialYear = GetFinancialYear();
        await _uow.Repository<LedgerEntry>().AddAsync(entry);
        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<LedgerEntry>> GetLedgerAsync(string accountName, DateTime? from, DateTime? to)
    {
        return await _uow.Repository<LedgerEntry>().GetAsync(
            l => l.AccountName == accountName &&
                 (!from.HasValue || l.EntryDate >= from.Value) &&
                 (!to.HasValue || l.EntryDate <= to.Value));
    }

    public async Task<TaxSummary> GetTaxSummaryAsync(int month, int year)
    {
        var existing = await _uow.Repository<TaxSummary>().FirstOrDefaultAsync(
            t => t.Month == month && t.Year == year);
        if (existing != null) return existing;

        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);

        var invoices = await _uow.Repository<Invoice>().GetAsync(
            inv => inv.InvoiceDate >= from && inv.InvoiceDate <= to && inv.Status != InvoiceStatus.Cancelled);
        var invoiceIds = invoices.Select(inv => inv.Id).ToHashSet();

        var invoiceItems = await _uow.Repository<InvoiceItem>().GetAsync(
            i => invoiceIds.Contains(i.InvoiceId));

        return new TaxSummary
        {
            Month = month,
            Year = year,
            CGSTCollected = invoiceItems.Sum(i => i.CGSTAmount),
            SGSTCollected = invoiceItems.Sum(i => i.SGSTAmount),
            IGSTCollected = invoiceItems.Sum(i => i.IGSTAmount),
            CessCollected = invoiceItems.Sum(i => i.CessAmount),
            TotalTaxCollected = invoiceItems.Sum(i => i.TotalTax),
            TaxableAmount = invoiceItems.Sum(i => i.TaxableAmount)
        };
    }

    public async Task<ProfitLossReport> GetProfitLossAsync(DateTime from, DateTime to)
    {
        var sales = await _uow.Repository<SalesOrder>().GetAsync(
            o => o.OrderDate >= from && o.OrderDate <= to && o.Status != OrderStatus.Cancelled);
        var salesOrderIds = sales.Select(o => o.Id).ToHashSet();
        var salesItems = await _uow.Repository<SalesOrderItem>().GetAsync(
            i => salesOrderIds.Contains(i.SalesOrderId));
        var totalExpenses = await _expenseService.GetTotalExpensesAsync(from, to, null);

        var revenue = sales.Sum(o => o.GrandTotal);
        var cogs = salesItems.Sum(i => i.CostPrice * i.Quantity);

        return new ProfitLossReport
        {
            TotalRevenue = revenue,
            CostOfGoods = cogs,
            GrossProfit = revenue - cogs,
            TotalExpenses = totalExpenses,
            NetProfit = revenue - cogs - totalExpenses,
            TaxCollected = sales.Sum(o => o.TaxAmount)
        };
    }

    public async Task<BalanceSheetReport> GetBalanceSheetAsync(DateTime asOfDate)
    {
        var receivables = await _uow.Repository<Customer>().SumAsync(c => c.IsActive, c => c.OutstandingBalance);
        var payables = await _uow.Repository<Supplier>().SumAsync(s => s.IsActive, s => s.OutstandingBalance);
        var products = await _uow.Repository<Product>().GetAsync(p => p.IsActive && p.TrackInventory);
        var inventoryValue = products.Sum(p => p.OpeningStock * p.CostPrice);

        return new BalanceSheetReport
        {
            AccountsReceivable = receivables,
            AccountsPayable = payables,
            InventoryValue = inventoryValue,
            TotalAssets = receivables + inventoryValue,
            TotalLiabilities = payables,
            Equity = (receivables + inventoryValue) - payables
        };
    }

    public async Task<CashFlowReport> GetCashFlowAsync(DateTime from, DateTime to)
    {
        var payments = await _uow.Repository<Payment>().GetAsync(
            p => p.PaymentDate >= from && p.PaymentDate <= to && p.Status == PaymentStatus.Completed);

        return new CashFlowReport
        {
            TotalInflow = payments.Where(p => !p.IsRefund && p.CustomerId.HasValue).Sum(p => p.Amount),
            TotalOutflow = payments.Where(p => p.IsRefund || p.SupplierId.HasValue).Sum(p => p.Amount),
            Entries = payments.Select(p => new CashFlowEntry
            {
                Date = p.PaymentDate,
                Description = p.Notes ?? p.PaymentNumber,
                Inflow = !p.IsRefund ? p.Amount : 0,
                Outflow = p.IsRefund ? p.Amount : 0,
                Reference = p.PaymentNumber
            }).ToList()
        };
    }

    public async Task<DayBookReport> GetDayBookAsync(DateTime date)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var sales = await _uow.Repository<SalesOrder>().GetAsync(
            o => o.OrderDate >= dayStart && o.OrderDate < dayEnd && o.Status != OrderStatus.Cancelled);
        var purchases = await _uow.Repository<PurchaseOrder>().GetAsync(
            po => po.OrderDate >= dayStart && po.OrderDate < dayEnd && po.Status != PurchaseOrderStatus.Cancelled);
        var expenses = await _uow.Repository<Expense>().GetAsync(
            e => e.ExpenseDate >= dayStart && e.ExpenseDate < dayEnd);
        var payments = await _uow.Repository<Payment>().GetAsync(
            p => p.PaymentDate >= dayStart && p.PaymentDate < dayEnd && p.Status == PaymentStatus.Completed);

        return new DayBookReport
        {
            Date = date,
            TotalSales = sales.Sum(o => o.GrandTotal),
            TotalPurchases = purchases.Sum(po => po.GrandTotal),
            TotalExpenses = expenses.Sum(e => e.TotalAmount),
            TotalPaymentsReceived = payments.Where(p => !p.IsRefund).Sum(p => p.Amount),
            TotalPaymentsMade = payments.Where(p => p.IsRefund || p.SupplierId.HasValue).Sum(p => p.Amount),
            TransactionCount = sales.Count + purchases.Count + expenses.Count
        };
    }

    private static int GetFinancialYear()
    {
        var now = DateTime.UtcNow;
        return now.Month >= 4 ? now.Year : now.Year - 1;
    }
}
