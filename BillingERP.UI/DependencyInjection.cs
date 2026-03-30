using BillingERP.Application.Services;
using BillingERP.Core.Interfaces;
using BillingERP.Infrastructure.Data;
using BillingERP.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingERP.UI;

public static class DependencyInjection
{
    public static IServiceCollection AddBillingERPServices(this IServiceCollection services, string dbPath)
    {
        var connectionString = $"Data Source={dbPath}";

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlite(connectionString);
            options.EnableSensitiveDataLogging(false);
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<ISalesService, SalesService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IAccountingService, AccountingService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IStoreProfileService, StoreProfileService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IAppSettingService, AppSettingService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddSingleton<IBackupService>(new BackupService(dbPath));

        return services;
    }

    public static async Task InitializeDatabaseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();

        await ApplySchemaUpdatesAsync(context);
        await SeedDefaultDataAsync(scope.ServiceProvider);
    }

    private static async Task ApplySchemaUpdatesAsync(AppDbContext context)
    {
        var conn = context.Database.GetDbConnection();
        await conn.OpenAsync();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA table_info('StoreProfiles')";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    columns.Add(reader.GetString(1));
            }

            var newColumns = new Dictionary<string, string>
            {
                ["RazorpayKeyId"] = "TEXT",
                ["RazorpayKeySecret"] = "TEXT",
                ["RazorpayMerchantName"] = "TEXT",
                ["RazorpayThemeColor"] = "TEXT DEFAULT '#1261a0'"
            };

            foreach (var (colName, colType) in newColumns)
            {
                if (!columns.Contains(colName))
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = $"ALTER TABLE StoreProfiles ADD COLUMN {colName} {colType}";
                    await alter.ExecuteNonQueryAsync();
                }
            }
        }
        finally
        {
            await conn.CloseAsync();
        }
    }

    private static async Task SeedDefaultDataAsync(IServiceProvider services)
    {
        var uow = services.GetRequiredService<IUnitOfWork>();

        var hasUsers = await uow.Repository<Core.Entities.User>().ExistsAsync(_ => true);
        if (!hasUsers)
        {
            var userService = services.GetRequiredService<IUserService>();
            await userService.CreateAsync(new Core.Entities.User
            {
                Username = "admin",
                FullName = "Administrator",
                Role = Core.Enums.UserRole.SuperAdmin,
                IsActive = true
            }, "admin@123");
        }

        var hasUnits = await uow.Repository<Core.Entities.Unit>().ExistsAsync(_ => true);
        if (!hasUnits)
        {
            var defaultUnits = new[]
            {
                new Core.Entities.Unit { Name = "Piece", ShortName = "Pcs" },
                new Core.Entities.Unit { Name = "Kilogram", ShortName = "Kg" },
                new Core.Entities.Unit { Name = "Gram", ShortName = "g" },
                new Core.Entities.Unit { Name = "Litre", ShortName = "L" },
                new Core.Entities.Unit { Name = "Millilitre", ShortName = "mL" },
                new Core.Entities.Unit { Name = "Meter", ShortName = "m" },
                new Core.Entities.Unit { Name = "Centimeter", ShortName = "cm" },
                new Core.Entities.Unit { Name = "Dozen", ShortName = "Dz" },
                new Core.Entities.Unit { Name = "Box", ShortName = "Box" },
                new Core.Entities.Unit { Name = "Packet", ShortName = "Pkt" },
                new Core.Entities.Unit { Name = "Pair", ShortName = "Pr" },
                new Core.Entities.Unit { Name = "Set", ShortName = "Set" },
            };
            await uow.Repository<Core.Entities.Unit>().AddRangeAsync(defaultUnits);
            await uow.SaveChangesAsync();
        }

        var hasWarehouses = await uow.Repository<Core.Entities.Warehouse>().ExistsAsync(_ => true);
        if (!hasWarehouses)
        {
            await uow.Repository<Core.Entities.Warehouse>().AddAsync(new Core.Entities.Warehouse
            {
                Name = "Main Store",
                Code = "MAIN",
                IsDefault = true,
                IsActive = true
            });
            await uow.SaveChangesAsync();
        }

        var hasProfile = await uow.Repository<Core.Entities.StoreProfile>().ExistsAsync(_ => true);
        if (!hasProfile)
        {
            await uow.Repository<Core.Entities.StoreProfile>().AddAsync(new Core.Entities.StoreProfile
            {
                StoreName = "My Store",
                Address = "Enter your address",
                City = "City",
                State = "State",
                PinCode = "000000",
                Phone = "0000000000"
            });
            await uow.SaveChangesAsync();
        }

        var hasSub = await uow.Repository<Core.Entities.Subscription>().ExistsAsync(_ => true);
        if (!hasSub)
        {
            await uow.Repository<Core.Entities.Subscription>().AddAsync(new Core.Entities.Subscription
            {
                LicenseKey = "TRIAL-" + Guid.NewGuid().ToString()[..8].ToUpper(),
                Plan = Core.Enums.SubscriptionPlan.Free,
                Status = Core.Enums.SubscriptionStatus.Trial,
                StartDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddDays(30),
                MaxUsers = 2,
                MaxProducts = 100,
                MaxInvoicesPerMonth = 50,
                MaxWarehouses = 1
            });
            await uow.SaveChangesAsync();
        }
    }
}
