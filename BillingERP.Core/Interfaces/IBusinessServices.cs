using BillingERP.Core.Entities;
using BillingERP.Core.Enums;

namespace BillingERP.Core.Interfaces;

public interface ICustomerService
{
    Task<Customer?> GetByIdAsync(Guid id);
    Task<Customer?> GetByPhoneAsync(string phone);
    Task<IReadOnlyList<Customer>> SearchAsync(string query, int page = 1, int pageSize = 50);
    Task<IReadOnlyList<Customer>> GetAllAsync(int page = 1, int pageSize = 50);
    Task<Customer> CreateAsync(Customer customer);
    Task UpdateAsync(Customer customer);
    Task DeleteAsync(Guid id);
    Task<decimal> GetOutstandingBalanceAsync(Guid customerId);
    Task UpdateLoyaltyPointsAsync(Guid customerId, int points, bool isEarning);
    Task<int> GetTotalCountAsync();
    Task<IReadOnlyList<Customer>> GetCustomersWithDueAsync();
}

public interface ISupplierService
{
    Task<Supplier?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<Supplier>> SearchAsync(string query, int page = 1, int pageSize = 50);
    Task<IReadOnlyList<Supplier>> GetAllAsync(int page = 1, int pageSize = 50);
    Task<Supplier> CreateAsync(Supplier supplier);
    Task UpdateAsync(Supplier supplier);
    Task DeleteAsync(Guid id);
    Task<decimal> GetOutstandingBalanceAsync(Guid supplierId);
    Task<int> GetTotalCountAsync();
}

public interface IPurchaseService
{
    Task<PurchaseOrder> CreateAsync(PurchaseOrder po);
    Task<PurchaseOrder?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<PurchaseOrder>> GetAllAsync(DateTime? from, DateTime? to, PurchaseOrderStatus? status = null, int page = 1, int pageSize = 50);
    Task<PurchaseOrder> UpdateAsync(PurchaseOrder po);
    Task ReceiveStockAsync(Guid poId, List<PurchaseOrderItem> receivedItems);
    Task CancelAsync(Guid id, string reason);
    Task<string> GeneratePONumberAsync();
}

public interface IPaymentService
{
    Task<Payment> RecordPaymentAsync(Payment payment);
    Task<IReadOnlyList<Payment>> GetPaymentsAsync(DateTime? from, DateTime? to, PaymentMethod? method = null, int page = 1, int pageSize = 50);
    Task<Payment?> GetByIdAsync(Guid id);
    Task<Payment> ProcessRefundAsync(Guid paymentId, decimal amount, string reason);
    Task<decimal> GetTotalCollectedAsync(DateTime from, DateTime to, PaymentMethod? method = null);
    Task<string> GeneratePaymentNumberAsync();
}
