using BillingERP.Core.Entities;
using BillingERP.Core.Enums;

namespace BillingERP.Core.Interfaces;

public interface IProductService
{
    Task<Product?> GetByIdAsync(Guid id);
    Task<Product?> GetByBarcodeAsync(string barcode);
    Task<Product?> GetBySKUAsync(string sku);
    Task<IReadOnlyList<Product>> SearchAsync(string query, int page = 1, int pageSize = 50);
    Task<IReadOnlyList<Product>> GetByCategoryAsync(Guid categoryId, int page = 1, int pageSize = 50);
    Task<IReadOnlyList<Product>> GetLowStockAsync(int page = 1, int pageSize = 50);
    Task<IReadOnlyList<Product>> GetExpiringSoonAsync(int daysThreshold = 30);
    Task<Product> CreateAsync(Product product);
    Task UpdateAsync(Product product);
    Task DeleteAsync(Guid id);
    Task<int> GetTotalCountAsync();
    Task UpdateStockAsync(Guid productId, decimal quantity, StockMovementType movementType, string? reference = null);
    Task<decimal> GetStockAsync(Guid productId, Guid? warehouseId = null);
    Task BulkImportAsync(IEnumerable<Product> products);
    Task<IReadOnlyList<Product>> GetAllActiveAsync();
}

public interface ICategoryService
{
    Task<IReadOnlyList<Category>> GetAllAsync();
    Task<IReadOnlyList<Category>> GetRootCategoriesAsync();
    Task<IReadOnlyList<Category>> GetSubCategoriesAsync(Guid parentId);
    Task<Category> CreateAsync(Category category);
    Task UpdateAsync(Category category);
    Task DeleteAsync(Guid id);
}

public interface IBrandService
{
    Task<IReadOnlyList<Brand>> GetAllAsync();
    Task<Brand> CreateAsync(Brand brand);
    Task UpdateAsync(Brand brand);
    Task DeleteAsync(Guid id);
}

public interface IUnitService
{
    Task<IReadOnlyList<Unit>> GetAllAsync();
    Task<Unit> CreateAsync(Unit unit);
    Task UpdateAsync(Unit unit);
    Task DeleteAsync(Guid id);
}
