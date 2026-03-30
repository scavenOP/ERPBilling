using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(IUnitOfWork uow, ILogger<InventoryService> logger)
    {
        _uow = uow;
        _logger = logger;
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

    public async Task AdjustStockAsync(Guid productId, decimal quantity, StockMovementType type, string? reference = null, Guid? warehouseId = null)
    {
        var product = await _uow.Repository<Product>().GetByIdAsync(productId)
            ?? throw new InvalidOperationException("Product not found.");

        var previousStock = product.OpeningStock;
        product.OpeningStock = type switch
        {
            StockMovementType.Purchase or StockMovementType.Return or StockMovementType.Opening => product.OpeningStock + quantity,
            StockMovementType.Sale or StockMovementType.Damage or StockMovementType.Expired => product.OpeningStock - quantity,
            StockMovementType.Adjustment => quantity,
            _ => product.OpeningStock
        };

        var movement = new StockMovement
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            MovementType = type,
            Quantity = quantity,
            BalanceAfter = product.OpeningStock,
            UnitCost = product.CostPrice,
            ReferenceNumber = reference
        };

        await _uow.Repository<StockMovement>().AddAsync(movement);
        await _uow.Repository<Product>().UpdateAsync(product);

        if (warehouseId.HasValue)
        {
            var ws = await _uow.Repository<WarehouseStock>().FirstOrDefaultAsync(
                w => w.ProductId == productId && w.WarehouseId == warehouseId.Value);
            if (ws != null)
            {
                ws.Quantity = type switch
                {
                    StockMovementType.Purchase or StockMovementType.Return => ws.Quantity + quantity,
                    StockMovementType.Sale or StockMovementType.Damage => ws.Quantity - quantity,
                    StockMovementType.Adjustment => quantity,
                    _ => ws.Quantity
                };
                await _uow.Repository<WarehouseStock>().UpdateAsync(ws);
            }
            else
            {
                await _uow.Repository<WarehouseStock>().AddAsync(new WarehouseStock
                {
                    ProductId = productId,
                    WarehouseId = warehouseId.Value,
                    Quantity = quantity
                });
            }
        }

        await _uow.SaveChangesAsync();
        _logger.LogInformation("Stock adjusted: {Product} {Type} {Qty} => {Balance}", product.Name, type, quantity, product.OpeningStock);
    }

    public async Task<IReadOnlyList<StockMovement>> GetMovementsAsync(Guid productId, DateTime? from = null, DateTime? to = null)
    {
        return await _uow.Repository<StockMovement>().GetAsync(
            m => m.ProductId == productId &&
                 (!from.HasValue || m.CreatedAt >= from.Value) &&
                 (!to.HasValue || m.CreatedAt <= to.Value));
    }

    public async Task<IReadOnlyList<WarehouseStock>> GetWarehouseStockAsync(Guid warehouseId, int page = 1, int pageSize = 50)
        => await _uow.Repository<WarehouseStock>().GetPagedAsync(page, pageSize, w => w.WarehouseId == warehouseId);

    public async Task TransferStockAsync(StockTransfer transfer)
    {
        await _uow.BeginTransactionAsync();
        try
        {
            transfer.TransferNumber = $"TRF-{DateTime.UtcNow:yyyyMMddHHmmss}";
            await _uow.Repository<StockTransfer>().AddAsync(transfer);

            foreach (var item in transfer.Items)
            {
                await AdjustStockAsync(item.ProductId, item.Quantity, StockMovementType.Transfer,
                    $"Out-{transfer.TransferNumber}", transfer.FromWarehouseId);
                await AdjustStockAsync(item.ProductId, item.Quantity, StockMovementType.Transfer,
                    $"In-{transfer.TransferNumber}", transfer.ToWarehouseId);
            }

            transfer.Status = "Completed";
            await _uow.SaveChangesAsync();
            await _uow.CommitTransactionAsync();
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<IReadOnlyList<Product>> GetLowStockProductsAsync(Guid? warehouseId = null)
        => await _uow.Repository<Product>().GetAsync(
            p => p.IsActive && p.TrackInventory && p.OpeningStock <= p.ReorderLevel);

    public async Task<IReadOnlyList<Product>> GetExpiringProductsAsync(int daysThreshold = 30, Guid? warehouseId = null)
    {
        var threshold = DateTime.UtcNow.AddDays(daysThreshold);
        return await _uow.Repository<Product>().GetAsync(
            p => p.IsActive && p.ExpiryDate != null && p.ExpiryDate <= threshold);
    }

    public async Task<StockValuationReport> GetStockValuationAsync(Guid? warehouseId = null)
    {
        var products = await _uow.Repository<Product>().GetAsync(p => p.IsActive && p.TrackInventory);
        var report = new StockValuationReport
        {
            TotalProducts = products.Count,
            Items = products.Select(p => new StockValuationItem
            {
                ProductId = p.Id,
                ProductName = p.Name,
                SKU = p.SKU,
                Stock = p.OpeningStock,
                CostPrice = p.CostPrice,
                SellingPrice = p.SellingPrice,
                CostValue = p.OpeningStock * p.CostPrice,
                SellingValue = p.OpeningStock * p.SellingPrice
            }).ToList()
        };

        report.TotalCostValue = report.Items.Sum(i => i.CostValue);
        report.TotalSellingValue = report.Items.Sum(i => i.SellingValue);
        report.PotentialProfit = report.TotalSellingValue - report.TotalCostValue;
        report.LowStockCount = products.Count(p => p.OpeningStock <= p.ReorderLevel && p.OpeningStock > 0);
        report.OutOfStockCount = products.Count(p => p.OpeningStock <= 0);

        return report;
    }
}

public class WarehouseService : IWarehouseService
{
    private readonly IUnitOfWork _uow;

    public WarehouseService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<Warehouse>> GetAllAsync()
        => await _uow.Repository<Warehouse>().GetAsync(w => w.IsActive);

    public async Task<Warehouse?> GetByIdAsync(Guid id)
        => await _uow.Repository<Warehouse>().GetByIdAsync(id);

    public async Task<Warehouse> CreateAsync(Warehouse warehouse)
    {
        await _uow.Repository<Warehouse>().AddAsync(warehouse);
        await _uow.SaveChangesAsync();
        return warehouse;
    }

    public async Task UpdateAsync(Warehouse warehouse)
    {
        await _uow.Repository<Warehouse>().UpdateAsync(warehouse);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _uow.Repository<Warehouse>().SoftDeleteAsync(id);
        await _uow.SaveChangesAsync();
    }

    public async Task<Warehouse?> GetDefaultAsync()
        => await _uow.Repository<Warehouse>().FirstOrDefaultAsync(w => w.IsDefault && w.IsActive);
}
