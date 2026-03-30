using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;

namespace BillingERP.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;
    public CategoryService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<Category>> GetAllAsync()
        => await _uow.Repository<Category>().GetAsync(c => c.IsActive);

    public async Task<IReadOnlyList<Category>> GetRootCategoriesAsync()
        => await _uow.Repository<Category>().GetAsync(c => c.IsActive && c.ParentCategoryId == null);

    public async Task<IReadOnlyList<Category>> GetSubCategoriesAsync(Guid parentId)
        => await _uow.Repository<Category>().GetAsync(c => c.IsActive && c.ParentCategoryId == parentId);

    public async Task<Category> CreateAsync(Category category)
    {
        await _uow.Repository<Category>().AddAsync(category);
        await _uow.SaveChangesAsync();
        return category;
    }

    public async Task UpdateAsync(Category category)
    {
        await _uow.Repository<Category>().UpdateAsync(category);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Category>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }
}

public class BrandService : IBrandService
{
    private readonly IUnitOfWork _uow;
    public BrandService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<Brand>> GetAllAsync()
        => await _uow.Repository<Brand>().GetAsync(b => b.IsActive);

    public async Task<Brand> CreateAsync(Brand brand)
    {
        await _uow.Repository<Brand>().AddAsync(brand);
        await _uow.SaveChangesAsync();
        return brand;
    }

    public async Task UpdateAsync(Brand brand)
    {
        await _uow.Repository<Brand>().UpdateAsync(brand);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Brand>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }
}

public class UnitService : IUnitService
{
    private readonly IUnitOfWork _uow;
    public UnitService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<Unit>> GetAllAsync()
        => await _uow.Repository<Unit>().GetAsync(u => u.IsActive);

    public async Task<Unit> CreateAsync(Unit unit)
    {
        await _uow.Repository<Unit>().AddAsync(unit);
        await _uow.SaveChangesAsync();
        return unit;
    }

    public async Task UpdateAsync(Unit unit)
    {
        await _uow.Repository<Unit>().UpdateAsync(unit);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Unit>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }
}

public class ReportService : IReportService
{
    private readonly ISalesService _salesService;
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly IExpenseService _expenseService;
    private readonly IUnitOfWork _uow;

    public ReportService(ISalesService salesService, IProductService productService,
        ICustomerService customerService, IExpenseService expenseService, IUnitOfWork uow)
    {
        _salesService = salesService;
        _productService = productService;
        _customerService = customerService;
        _expenseService = expenseService;
        _uow = uow;
    }

    public async Task<SalesSummary> GetSalesSummaryAsync(DateTime from, DateTime to)
        => await _salesService.GetSalesSummaryAsync(from, to);

    public Task<byte[]> ExportSalesReportAsync(DateTime from, DateTime to, string format = "pdf")
        => Task.FromResult(Array.Empty<byte>());

    public Task<byte[]> ExportStockReportAsync(string format = "pdf")
        => Task.FromResult(Array.Empty<byte>());

    public Task<byte[]> ExportGSTReportAsync(int month, int year, string format = "pdf")
        => Task.FromResult(Array.Empty<byte>());

    public Task<byte[]> ExportCustomerReportAsync(string format = "pdf")
        => Task.FromResult(Array.Empty<byte>());

    public Task<byte[]> ExportProfitLossAsync(DateTime from, DateTime to, string format = "pdf")
        => Task.FromResult(Array.Empty<byte>());

    public async Task<DashboardData> GetDashboardDataAsync()
    {
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var todaySummary = await _salesService.GetSalesSummaryAsync(today, today.AddDays(1));
        var monthSummary = await _salesService.GetSalesSummaryAsync(monthStart, today.AddDays(1));

        var totalProducts = await _productService.GetTotalCountAsync();
        var lowStock = await _productService.GetLowStockAsync(1, int.MaxValue);
        var totalCustomers = await _customerService.GetTotalCountAsync();
        var expiring = await _productService.GetExpiringSoonAsync(30);
        var pendingPOs = await _uow.Repository<PurchaseOrder>().CountAsync(
            po => po.Status == PurchaseOrderStatus.Draft || po.Status == PurchaseOrderStatus.Sent);

        var receivables = await _uow.Repository<Customer>().SumAsync(c => c.IsActive, c => c.OutstandingBalance);
        var payables = await _uow.Repository<Supplier>().SumAsync(s => s.IsActive, s => s.OutstandingBalance);

        var last7DaysSales = new List<decimal>();
        var last7DaysProfit = new List<decimal>();
        var last7DaysLabels = new List<string>();
        for (int i = 6; i >= 0; i--)
        {
            var day = today.AddDays(-i);
            var daySummary = await _salesService.GetSalesSummaryAsync(day, day.AddDays(1));
            last7DaysSales.Add(daySummary.TotalSales);
            last7DaysProfit.Add(daySummary.GrossProfit);
            last7DaysLabels.Add(day.ToString("dd MMM"));
        }

        return new DashboardData
        {
            TodaySales = todaySummary.TotalSales,
            TodayProfit = todaySummary.GrossProfit,
            TodayTransactions = todaySummary.TotalTransactions,
            MonthSales = monthSummary.TotalSales,
            MonthProfit = monthSummary.GrossProfit,
            TotalProducts = totalProducts,
            LowStockCount = lowStock.Count,
            TotalCustomers = totalCustomers,
            OutstandingReceivables = receivables,
            OutstandingPayables = payables,
            Last7DaysSales = last7DaysSales,
            Last7DaysProfit = last7DaysProfit,
            Last7DaysLabels = last7DaysLabels,
            TopSellingProducts = todaySummary.TopProducts,
            ExpiringProductsCount = expiring.Count,
            PendingPurchaseOrders = pendingPOs,
            PaymentMethodBreakdown = new Dictionary<string, decimal>
            {
                ["Cash"] = todaySummary.CashSales,
                ["UPI"] = todaySummary.UPISales,
                ["Card"] = todaySummary.CardSales,
                ["Credit"] = todaySummary.CreditSales
            }
        };
    }
}
