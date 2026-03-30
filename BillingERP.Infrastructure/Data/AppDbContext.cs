using BillingERP.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillingERP.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<StoreProfile> StoreProfiles => Set<StoreProfile>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferItem> StockTransferItems => Set<StockTransferItem>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<TaxSummary> TaxSummaries => Set<TaxSummary>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SyncLog> SyncLogs => Set<SyncLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(
                    BuildSoftDeleteFilter(entityType.ClrType));
            }
        }

        modelBuilder.Entity<Product>(e =>
        {
            e.HasIndex(p => p.SKU).IsUnique();
            e.HasIndex(p => p.Barcode);
            e.HasIndex(p => p.Name);
            e.HasIndex(p => p.IsActive);
            e.Property(p => p.CostPrice).HasPrecision(18, 4);
            e.Property(p => p.SellingPrice).HasPrecision(18, 4);
            e.Property(p => p.MRP).HasPrecision(18, 4);
            e.Property(p => p.WholesalePrice).HasPrecision(18, 4);
            e.Property(p => p.MinSellingPrice).HasPrecision(18, 4);
            e.Property(p => p.TaxRate).HasPrecision(5, 2);
            e.Property(p => p.ReorderLevel).HasPrecision(18, 4);
            e.Property(p => p.MaxStockLevel).HasPrecision(18, 4);
            e.Property(p => p.OpeningStock).HasPrecision(18, 4);
            e.Property(p => p.Weight).HasPrecision(18, 4);
            e.Property(p => p.DiscountValue).HasPrecision(18, 4);
        });

        modelBuilder.Entity<ProductVariant>(e =>
        {
            e.HasIndex(p => p.SKU);
            e.HasIndex(p => p.Barcode);
            e.Property(p => p.CostPrice).HasPrecision(18, 4);
            e.Property(p => p.SellingPrice).HasPrecision(18, 4);
            e.Property(p => p.MRP).HasPrecision(18, 4);
            e.Property(p => p.Stock).HasPrecision(18, 4);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.HasIndex(c => c.Name);
            e.HasOne(c => c.ParentCategory)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(c => c.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.DefaultTaxRate).HasPrecision(5, 2);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.HasIndex(c => c.Phone);
            e.HasIndex(c => c.Name);
            e.HasIndex(c => c.GSTIN);
            e.Property(c => c.CreditLimit).HasPrecision(18, 4);
            e.Property(c => c.OutstandingBalance).HasPrecision(18, 4);
        });

        modelBuilder.Entity<Supplier>(e =>
        {
            e.HasIndex(s => s.Phone);
            e.HasIndex(s => s.Name);
            e.HasIndex(s => s.GSTIN);
            e.Property(s => s.OutstandingBalance).HasPrecision(18, 4);
        });

        modelBuilder.Entity<SalesOrder>(e =>
        {
            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.HasIndex(o => o.OrderDate);
            e.HasIndex(o => o.Status);
            e.Property(o => o.SubTotal).HasPrecision(18, 4);
            e.Property(o => o.TaxAmount).HasPrecision(18, 4);
            e.Property(o => o.DiscountAmount).HasPrecision(18, 4);
            e.Property(o => o.DiscountValue).HasPrecision(18, 4);
            e.Property(o => o.RoundOff).HasPrecision(18, 4);
            e.Property(o => o.GrandTotal).HasPrecision(18, 4);
            e.Property(o => o.PaidAmount).HasPrecision(18, 4);
            e.Property(o => o.ChangeAmount).HasPrecision(18, 4);
            e.Property(o => o.DueAmount).HasPrecision(18, 4);
        });

        modelBuilder.Entity<SalesOrderItem>(e =>
        {
            e.Property(i => i.Quantity).HasPrecision(18, 4);
            e.Property(i => i.UnitPrice).HasPrecision(18, 4);
            e.Property(i => i.CostPrice).HasPrecision(18, 4);
            e.Property(i => i.DiscountValue).HasPrecision(18, 4);
            e.Property(i => i.DiscountAmount).HasPrecision(18, 4);
            e.Property(i => i.TaxRate).HasPrecision(5, 2);
            e.Property(i => i.TaxAmount).HasPrecision(18, 4);
            e.Property(i => i.CGSTAmount).HasPrecision(18, 4);
            e.Property(i => i.SGSTAmount).HasPrecision(18, 4);
            e.Property(i => i.IGSTAmount).HasPrecision(18, 4);
            e.Property(i => i.LineTotal).HasPrecision(18, 4);
        });

        modelBuilder.Entity<Invoice>(e =>
        {
            e.HasIndex(i => i.InvoiceNumber).IsUnique();
            e.HasIndex(i => i.InvoiceDate);
            e.HasIndex(i => i.Status);
            e.Property(i => i.SubTotal).HasPrecision(18, 4);
            e.Property(i => i.CGSTTotal).HasPrecision(18, 4);
            e.Property(i => i.SGSTTotal).HasPrecision(18, 4);
            e.Property(i => i.IGSTTotal).HasPrecision(18, 4);
            e.Property(i => i.CessTotal).HasPrecision(18, 4);
            e.Property(i => i.TaxTotal).HasPrecision(18, 4);
            e.Property(i => i.DiscountTotal).HasPrecision(18, 4);
            e.Property(i => i.RoundOff).HasPrecision(18, 4);
            e.Property(i => i.GrandTotal).HasPrecision(18, 4);
            e.Property(i => i.PaidAmount).HasPrecision(18, 4);
            e.Property(i => i.DueAmount).HasPrecision(18, 4);
        });

        modelBuilder.Entity<InvoiceItem>(e =>
        {
            e.Property(i => i.Quantity).HasPrecision(18, 4);
            e.Property(i => i.UnitPrice).HasPrecision(18, 4);
            e.Property(i => i.DiscountValue).HasPrecision(18, 4);
            e.Property(i => i.DiscountAmount).HasPrecision(18, 4);
            e.Property(i => i.TaxableAmount).HasPrecision(18, 4);
            e.Property(i => i.TaxRate).HasPrecision(5, 2);
            e.Property(i => i.CGSTRate).HasPrecision(5, 2);
            e.Property(i => i.CGSTAmount).HasPrecision(18, 4);
            e.Property(i => i.SGSTRate).HasPrecision(5, 2);
            e.Property(i => i.SGSTAmount).HasPrecision(18, 4);
            e.Property(i => i.IGSTRate).HasPrecision(5, 2);
            e.Property(i => i.IGSTAmount).HasPrecision(18, 4);
            e.Property(i => i.CessRate).HasPrecision(5, 2);
            e.Property(i => i.CessAmount).HasPrecision(18, 4);
            e.Property(i => i.TotalTax).HasPrecision(18, 4);
            e.Property(i => i.LineTotal).HasPrecision(18, 4);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasIndex(p => p.PaymentNumber);
            e.HasIndex(p => p.PaymentDate);
            e.Property(p => p.Amount).HasPrecision(18, 4);
        });

        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.HasIndex(p => p.PONumber).IsUnique();
            e.HasIndex(p => p.OrderDate);
            e.Property(p => p.SubTotal).HasPrecision(18, 4);
            e.Property(p => p.TaxAmount).HasPrecision(18, 4);
            e.Property(p => p.DiscountAmount).HasPrecision(18, 4);
            e.Property(p => p.ShippingCost).HasPrecision(18, 4);
            e.Property(p => p.GrandTotal).HasPrecision(18, 4);
            e.Property(p => p.PaidAmount).HasPrecision(18, 4);
            e.Property(p => p.DueAmount).HasPrecision(18, 4);
        });

        modelBuilder.Entity<PurchaseOrderItem>(e =>
        {
            e.Property(i => i.Quantity).HasPrecision(18, 4);
            e.Property(i => i.ReceivedQuantity).HasPrecision(18, 4);
            e.Property(i => i.UnitCost).HasPrecision(18, 4);
            e.Property(i => i.TaxRate).HasPrecision(5, 2);
            e.Property(i => i.TaxAmount).HasPrecision(18, 4);
            e.Property(i => i.DiscountAmount).HasPrecision(18, 4);
            e.Property(i => i.LineTotal).HasPrecision(18, 4);
        });

        modelBuilder.Entity<WarehouseStock>(e =>
        {
            e.HasIndex(w => new { w.WarehouseId, w.ProductId, w.VariantId }).IsUnique();
            e.Property(w => w.Quantity).HasPrecision(18, 4);
            e.Property(w => w.ReservedQuantity).HasPrecision(18, 4);
            e.Ignore(w => w.AvailableQuantity);
        });

        modelBuilder.Entity<StockMovement>(e =>
        {
            e.HasIndex(s => s.ProductId);
            e.HasIndex(s => new { s.ProductId, s.CreatedAt });
            e.Property(s => s.Quantity).HasPrecision(18, 4);
            e.Property(s => s.BalanceAfter).HasPrecision(18, 4);
            e.Property(s => s.UnitCost).HasPrecision(18, 4);
        });

        modelBuilder.Entity<Expense>(e =>
        {
            e.HasIndex(x => x.ExpenseNumber);
            e.HasIndex(x => x.ExpenseDate);
            e.Property(x => x.Amount).HasPrecision(18, 4);
            e.Property(x => x.TaxAmount).HasPrecision(18, 4);
            e.Property(x => x.TotalAmount).HasPrecision(18, 4);
        });

        modelBuilder.Entity<LedgerEntry>(e =>
        {
            e.HasIndex(l => l.AccountName);
            e.HasIndex(l => l.EntryDate);
            e.Property(l => l.Debit).HasPrecision(18, 4);
            e.Property(l => l.Credit).HasPrecision(18, 4);
            e.Property(l => l.Balance).HasPrecision(18, 4);
        });

        modelBuilder.Entity<TaxSummary>(e =>
        {
            e.HasIndex(t => new { t.Month, t.Year }).IsUnique();
            e.Property(t => t.TaxableAmount).HasPrecision(18, 4);
            e.Property(t => t.CGSTCollected).HasPrecision(18, 4);
            e.Property(t => t.SGSTCollected).HasPrecision(18, 4);
            e.Property(t => t.IGSTCollected).HasPrecision(18, 4);
            e.Property(t => t.CessCollected).HasPrecision(18, 4);
            e.Property(t => t.TotalTaxCollected).HasPrecision(18, 4);
            e.Property(t => t.CGSTPaid).HasPrecision(18, 4);
            e.Property(t => t.SGSTPaid).HasPrecision(18, 4);
            e.Property(t => t.IGSTPaid).HasPrecision(18, 4);
            e.Property(t => t.CessPaid).HasPrecision(18, 4);
            e.Property(t => t.TotalTaxPaid).HasPrecision(18, 4);
            e.Property(t => t.NetTaxPayable).HasPrecision(18, 4);
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.HasIndex(s => s.LicenseKey).IsUnique();
            e.Property(s => s.AmountPaid).HasPrecision(18, 4);
        });

        modelBuilder.Entity<AppSetting>(e =>
        {
            e.HasIndex(a => a.Key).IsUnique();
        });

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
        });
    }

    private static System.Linq.Expressions.LambdaExpression BuildSoftDeleteFilter(Type entityType)
    {
        var parameter = System.Linq.Expressions.Expression.Parameter(entityType, "e");
        var property = System.Linq.Expressions.Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
        var condition = System.Linq.Expressions.Expression.Equal(property, System.Linq.Expressions.Expression.Constant(false));
        return System.Linq.Expressions.Expression.Lambda(condition, parameter);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    entry.Entity.Version = 1;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    entry.Entity.Version++;
                    break;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
