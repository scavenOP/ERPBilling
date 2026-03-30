using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public BarcodeFormat BarcodeFormat { get; set; } = BarcodeFormat.EAN13;
    public string? HSNCode { get; set; }
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public Guid? BrandId { get; set; }
    public Brand? Brand { get; set; }
    public Guid UnitId { get; set; }
    public Unit Unit { get; set; } = null!;

    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? MRP { get; set; }
    public decimal? WholesalePrice { get; set; }
    public decimal? MinSellingPrice { get; set; }

    public TaxType TaxType { get; set; } = TaxType.GST;
    public decimal TaxRate { get; set; }
    public bool IsTaxInclusive { get; set; }

    public decimal ReorderLevel { get; set; }
    public decimal? MaxStockLevel { get; set; }
    public decimal OpeningStock { get; set; }

    public string? ImagePath { get; set; }
    public bool IsActive { get; set; } = true;
    public bool TrackInventory { get; set; } = true;
    public bool AllowNegativeStock { get; set; }

    public decimal? Weight { get; set; }
    public string? WeightUnit { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? BatchNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string? Location { get; set; }
    public string? Tags { get; set; }

    public DiscountType DiscountType { get; set; } = DiscountType.None;
    public decimal DiscountValue { get; set; }

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    public ICollection<WarehouseStock> WarehouseStocks { get; set; } = new List<WarehouseStock>();
}

public class ProductVariant : BaseEntity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string VariantName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string? Barcode { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? MRP { get; set; }
    public decimal Stock { get; set; }
    public string? Attributes { get; set; }
    public bool IsActive { get; set; } = true;
}
