using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IUnitOfWork uow, ILogger<CustomerService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Customer?> GetByIdAsync(Guid id) => await _uow.Repository<Customer>().GetByIdAsync(id);

    public async Task<Customer?> GetByPhoneAsync(string phone)
        => await _uow.Repository<Customer>().FirstOrDefaultAsync(c => c.Phone == phone && c.IsActive);

    public async Task<IReadOnlyList<Customer>> SearchAsync(string query, int page = 1, int pageSize = 50)
    {
        var q = query.ToLowerInvariant();
        return await _uow.Repository<Customer>().GetPagedAsync(page, pageSize,
            c => c.IsActive && (c.Name.ToLower().Contains(q) || (c.Phone != null && c.Phone.Contains(q)) || (c.GSTIN != null && c.GSTIN.Contains(q))),
            c => c.Name);
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(int page = 1, int pageSize = 50)
        => await _uow.Repository<Customer>().GetPagedAsync(page, pageSize, c => c.IsActive, c => c.Name);

    public async Task<Customer> CreateAsync(Customer customer)
    {
        await _uow.Repository<Customer>().AddAsync(customer);
        await _uow.SaveChangesAsync();
        _logger.LogInformation("Customer created: {Name}", customer.Name);
        return customer;
    }

    public async Task UpdateAsync(Customer customer)
    {
        await _uow.Repository<Customer>().UpdateAsync(customer);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Customer>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }

    public async Task<decimal> GetOutstandingBalanceAsync(Guid customerId)
    {
        var c = await _uow.Repository<Customer>().GetByIdAsync(customerId);
        return c?.OutstandingBalance ?? 0;
    }

    public async Task UpdateLoyaltyPointsAsync(Guid customerId, int points, bool isEarning)
    {
        var customer = await _uow.Repository<Customer>().GetByIdAsync(customerId)
            ?? throw new InvalidOperationException("Customer not found.");

        customer.LoyaltyPoints = isEarning ? customer.LoyaltyPoints + points : customer.LoyaltyPoints - points;
        if (customer.LoyaltyPoints < 0) customer.LoyaltyPoints = 0;

        customer.LoyaltyTier = customer.LoyaltyPoints switch
        {
            >= 10000 => LoyaltyTier.Diamond,
            >= 5000 => LoyaltyTier.Platinum,
            >= 2000 => LoyaltyTier.Gold,
            >= 500 => LoyaltyTier.Silver,
            _ => LoyaltyTier.Bronze
        };

        await _uow.Repository<Customer>().UpdateAsync(customer);
        await _uow.SaveChangesAsync();
    }

    public async Task<int> GetTotalCountAsync() => await _uow.Repository<Customer>().CountAsync(c => c.IsActive);

    public async Task<IReadOnlyList<Customer>> GetCustomersWithDueAsync()
        => await _uow.Repository<Customer>().GetAsync(c => c.IsActive && c.OutstandingBalance > 0);
}

public class SupplierService : ISupplierService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<SupplierService> _logger;

    public SupplierService(IUnitOfWork uow, ILogger<SupplierService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Supplier?> GetByIdAsync(Guid id) => await _uow.Repository<Supplier>().GetByIdAsync(id);

    public async Task<IReadOnlyList<Supplier>> SearchAsync(string query, int page = 1, int pageSize = 50)
    {
        var q = query.ToLowerInvariant();
        return await _uow.Repository<Supplier>().GetPagedAsync(page, pageSize,
            s => s.IsActive && (s.Name.ToLower().Contains(q) || (s.CompanyName != null && s.CompanyName.ToLower().Contains(q))),
            s => s.Name);
    }

    public async Task<IReadOnlyList<Supplier>> GetAllAsync(int page = 1, int pageSize = 50)
        => await _uow.Repository<Supplier>().GetPagedAsync(page, pageSize, s => s.IsActive, s => s.Name);

    public async Task<Supplier> CreateAsync(Supplier supplier)
    {
        await _uow.Repository<Supplier>().AddAsync(supplier);
        await _uow.SaveChangesAsync();
        return supplier;
    }

    public async Task UpdateAsync(Supplier supplier)
    {
        await _uow.Repository<Supplier>().UpdateAsync(supplier);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Supplier>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }

    public async Task<decimal> GetOutstandingBalanceAsync(Guid supplierId)
    {
        var s = await _uow.Repository<Supplier>().GetByIdAsync(supplierId);
        return s?.OutstandingBalance ?? 0;
    }

    public async Task<int> GetTotalCountAsync() => await _uow.Repository<Supplier>().CountAsync(s => s.IsActive);
}
