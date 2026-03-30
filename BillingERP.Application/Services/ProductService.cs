using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IUnitOfWork uow, ILogger<ProductService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Product?> GetByIdAsync(Guid id)
        => await _uow.Repository<Product>().GetByIdAsync(id);

    public async Task<Product?> GetByBarcodeAsync(string barcode)
        => await _uow.Repository<Product>().FirstOrDefaultAsync(p => p.Barcode == barcode && p.IsActive);

    public async Task<Product?> GetBySKUAsync(string sku)
        => await _uow.Repository<Product>().FirstOrDefaultAsync(p => p.SKU == sku && p.IsActive);

    public async Task<IReadOnlyList<Product>> SearchAsync(string query, int page = 1, int pageSize = 50)
    {
        var q = query.ToLowerInvariant();
        return await _uow.Repository<Product>().GetPagedAsync(page, pageSize,
            p => p.IsActive && (
                p.Name.ToLower().Contains(q) ||
                p.SKU.ToLower().Contains(q) ||
                (p.Barcode != null && p.Barcode.Contains(q)) ||
                (p.Tags != null && p.Tags.ToLower().Contains(q))
            ),
            p => p.Name);
    }

    public async Task<IReadOnlyList<Product>> GetByCategoryAsync(Guid categoryId, int page = 1, int pageSize = 50)
        => await _uow.Repository<Product>().GetPagedAsync(page, pageSize,
            p => p.CategoryId == categoryId && p.IsActive, p => p.Name);

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(int page = 1, int pageSize = 50)
        => await _uow.Repository<Product>().GetPagedAsync(page, pageSize,
            p => p.IsActive && p.TrackInventory && p.OpeningStock <= p.ReorderLevel,
            p => p.OpeningStock);

    public async Task<IReadOnlyList<Product>> GetExpiringSoonAsync(int daysThreshold = 30)
    {
        var threshold = DateTime.UtcNow.AddDays(daysThreshold);
        return await _uow.Repository<Product>().GetAsync(
            p => p.IsActive && p.ExpiryDate != null && p.ExpiryDate <= threshold);
    }

    public async Task<Product> CreateAsync(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.SKU))
            product.SKU = $"SKU-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

        var exists = await _uow.Repository<Product>().ExistsAsync(p => p.SKU == product.SKU);
        if (exists) throw new InvalidOperationException($"Product with SKU '{product.SKU}' already exists.");

        await _uow.Repository<Product>().AddAsync(product);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Product created: {ProductName} ({SKU})", product.Name, product.SKU);
        return product;
    }

    public async Task UpdateAsync(Product product)
    {
        product.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Product>().UpdateAsync(product);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Product>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }

    public async Task<int> GetTotalCountAsync()
        => await _uow.Repository<Product>().CountAsync(p => p.IsActive);

    public async Task UpdateStockAsync(Guid productId, decimal quantity, StockMovementType movementType, string? reference = null)
    {
        var product = await _uow.Repository<Product>().GetByIdAsync(productId)
            ?? throw new InvalidOperationException("Product not found.");

        var previousStock = product.OpeningStock;
        product.OpeningStock = movementType switch
        {
            StockMovementType.Purchase or StockMovementType.Return or StockMovementType.Opening
                => product.OpeningStock + quantity,
            StockMovementType.Sale or StockMovementType.Damage or StockMovementType.Expired
                => product.OpeningStock - quantity,
            StockMovementType.Adjustment => quantity,
            _ => product.OpeningStock
        };

        if (!product.AllowNegativeStock && product.OpeningStock < 0)
            throw new InvalidOperationException($"Insufficient stock for '{product.Name}'. Available: {previousStock}");

        var movement = new StockMovement
        {
            ProductId = productId,
            MovementType = movementType,
            Quantity = quantity,
            BalanceAfter = product.OpeningStock,
            UnitCost = product.CostPrice,
            ReferenceNumber = reference
        };

        await _uow.Repository<StockMovement>().AddAsync(movement);
        await _uow.Repository<Product>().UpdateAsync(product);
        await _uow.SaveChangesAsync();
    }

    public async Task<decimal> GetStockAsync(Guid productId, Guid? warehouseId = null)
    {
        if (warehouseId.HasValue)
        {
            var ws = await _uow.Repository<WarehouseStock>().FirstOrDefaultAsync(
                w => w.ProductId == productId && w.WarehouseId == warehouseId.Value);
            return ws?.Quantity ?? 0;
        }
        var product = await _uow.Repository<Product>().GetByIdAsync(productId);
        return product?.OpeningStock ?? 0;
    }

    public async Task BulkImportAsync(IEnumerable<Product> products)
    {
        await _uow.BeginTransactionAsync();
        try
        {
            await _uow.Repository<Product>().AddRangeAsync(products);
            await _uow.SaveChangesAsync();
            await _uow.CommitTransactionAsync();
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<IReadOnlyList<Product>> GetAllActiveAsync()
        => await _uow.Repository<Product>().GetAsync(p => p.IsActive);
}
