using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? ParentCategoryId { get; set; }
    public Category? ParentCategory { get; set; }
    public string? ImagePath { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string? HSNCode { get; set; }
    public decimal DefaultTaxRate { get; set; }
    public TaxType DefaultTaxType { get; set; } = TaxType.GST;
    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Category> SubCategories { get; set; } = new List<Category>();
}

public class Brand : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoPath { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Unit : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public decimal? ConversionFactor { get; set; }
    public Guid? BaseUnitId { get; set; }
    public Unit? BaseUnit { get; set; }
}
