using System.Security.Cryptography;
using System.Text;
using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<UserService> _logger;

    public UserService(IUnitOfWork uow, ILogger<UserService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<User?> AuthenticateAsync(string username, string password)
    {
        var user = await _uow.Repository<User>().FirstOrDefaultAsync(
            u => u.Username.ToLower() == username.ToLower() && u.IsActive);
        if (user == null) return null;

        if (!VerifyPassword(password, user.PasswordHash)) return null;

        user.LastLoginAt = DateTime.UtcNow;
        await _uow.Repository<User>().UpdateAsync(user);
        await _uow.SaveChangesAsync();
        return user;
    }

    public async Task<User?> AuthenticateByPinAsync(string pin)
    {
        return await _uow.Repository<User>().FirstOrDefaultAsync(u => u.Pin == pin && u.IsActive);
    }

    public async Task<User?> GetByIdAsync(Guid id) => await _uow.Repository<User>().GetByIdAsync(id);

    public async Task<IReadOnlyList<User>> GetAllAsync()
        => await _uow.Repository<User>().GetAsync(u => u.IsActive);

    public async Task<User> CreateAsync(User user, string password)
    {
        var exists = await _uow.Repository<User>().ExistsAsync(u => u.Username.ToLower() == user.Username.ToLower());
        if (exists) throw new InvalidOperationException("Username already exists.");

        user.PasswordHash = HashPassword(password);
        await _uow.Repository<User>().AddAsync(user);
        await _uow.SaveChangesAsync();
        _logger.LogInformation("User created: {Username}", user.Username);
        return user;
    }

    public async Task UpdateAsync(User user)
    {
        await _uow.Repository<User>().UpdateAsync(user);
        await _uow.SaveChangesAsync();
    }

    public async Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId)
            ?? throw new InvalidOperationException("User not found.");
        if (!VerifyPassword(currentPassword, user.PasswordHash))
            throw new InvalidOperationException("Current password is incorrect.");

        user.PasswordHash = HashPassword(newPassword);
        await _uow.Repository<User>().UpdateAsync(user);
        await _uow.SaveChangesAsync();
    }

    public async Task DeactivateAsync(Guid id)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("User not found.");
        user.IsActive = false;
        await _uow.Repository<User>().UpdateAsync(user);
        await _uow.SaveChangesAsync();
    }

    public Task<bool> ValidatePermissionAsync(Guid userId, string permission) => Task.FromResult(true);

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var salt = Guid.NewGuid().ToString();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(salt + password));
        return $"{salt}:{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2) return false;

        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(parts[0] + password));
        return Convert.ToBase64String(hash) == parts[1];
    }
}

public class StoreProfileService : IStoreProfileService
{
    private readonly IUnitOfWork _uow;

    public StoreProfileService(IUnitOfWork uow) => _uow = uow;

    public async Task<StoreProfile?> GetAsync()
        => await _uow.Repository<StoreProfile>().FirstOrDefaultAsync(_ => true);

    public async Task<StoreProfile> SaveAsync(StoreProfile profile)
    {
        var existing = await GetAsync();
        if (existing != null)
        {
            profile.Id = existing.Id;
            await _uow.Repository<StoreProfile>().UpdateAsync(profile);
        }
        else
        {
            await _uow.Repository<StoreProfile>().AddAsync(profile);
        }
        await _uow.SaveChangesAsync();
        return profile;
    }

    public async Task<string> GetNextInvoiceNumberAsync()
    {
        var profile = await GetAsync();
        var prefix = profile?.InvoicePrefix ?? "INV";
        var next = profile?.NextInvoiceNumber ?? 1;
        return $"{prefix}-{next:D6}";
    }

    public async Task IncrementInvoiceCounterAsync()
    {
        var profile = await GetAsync();
        if (profile != null)
        {
            profile.NextInvoiceNumber++;
            await _uow.Repository<StoreProfile>().UpdateAsync(profile);
            await _uow.SaveChangesAsync();
        }
    }
}

public class SubscriptionService : ISubscriptionService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(IUnitOfWork uow, ILogger<SubscriptionService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Subscription?> GetCurrentAsync()
        => await _uow.Repository<Subscription>().FirstOrDefaultAsync(
            s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial);

    public async Task<bool> ActivateAsync(string licenseKey)
    {
        var sub = new Subscription
        {
            LicenseKey = licenseKey,
            Plan = SubscriptionPlan.Professional,
            Status = SubscriptionStatus.Active,
            StartDate = DateTime.UtcNow,
            ExpiryDate = DateTime.UtcNow.AddYears(1),
            MaxUsers = 10,
            MaxProducts = 50000,
            MaxInvoicesPerMonth = 10000,
            MaxWarehouses = 5,
            CloudSyncEnabled = true,
            AdvancedReportsEnabled = true,
            ActivatedMachineId = Environment.MachineName
        };

        await _uow.Repository<Subscription>().AddAsync(sub);
        await _uow.SaveChangesAsync();
        _logger.LogInformation("Subscription activated: {Key}", licenseKey);
        return true;
    }

    public async Task<bool> ValidateAsync()
    {
        var sub = await GetCurrentAsync();
        if (sub == null) return false;
        if (sub.ExpiryDate.HasValue && sub.ExpiryDate < DateTime.UtcNow)
        {
            sub.Status = SubscriptionStatus.Expired;
            await _uow.Repository<Subscription>().UpdateAsync(sub);
            await _uow.SaveChangesAsync();
            return false;
        }
        return true;
    }

    public async Task<bool> CanPerformActionAsync(string action)
    {
        var sub = await GetCurrentAsync();
        return sub != null && (sub.Status == SubscriptionStatus.Active || sub.Status == SubscriptionStatus.Trial);
    }

    public async Task<int> GetRemainingInvoicesAsync()
    {
        var sub = await GetCurrentAsync();
        if (sub == null) return 0;
        var thisMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var count = await _uow.Repository<Invoice>().CountAsync(i => i.InvoiceDate >= thisMonth);
        return sub.MaxInvoicesPerMonth - count;
    }

    public async Task UpdateSubscriptionAsync(Subscription subscription)
    {
        await _uow.Repository<Subscription>().UpdateAsync(subscription);
        await _uow.SaveChangesAsync();
    }
}

public class AppSettingService : IAppSettingService
{
    private readonly IUnitOfWork _uow;

    public AppSettingService(IUnitOfWork uow) => _uow = uow;

    public async Task<string?> GetAsync(string key)
    {
        var setting = await _uow.Repository<AppSetting>().FirstOrDefaultAsync(s => s.Key == key);
        return setting?.Value;
    }

    public async Task<T?> GetAsync<T>(string key) where T : struct
    {
        var value = await GetAsync(key);
        if (value == null) return null;
        try { return (T)Convert.ChangeType(value, typeof(T)); }
        catch { return null; }
    }

    public async Task SetAsync(string key, string value, string? group = null, string? description = null)
    {
        var existing = await _uow.Repository<AppSetting>().FirstOrDefaultAsync(s => s.Key == key);
        if (existing != null)
        {
            existing.Value = value;
            existing.Group = group ?? existing.Group;
            existing.Description = description ?? existing.Description;
            await _uow.Repository<AppSetting>().UpdateAsync(existing);
        }
        else
        {
            await _uow.Repository<AppSetting>().AddAsync(new AppSetting
            {
                Key = key, Value = value, Group = group, Description = description
            });
        }
        await _uow.SaveChangesAsync();
    }

    public async Task<Dictionary<string, string>> GetByGroupAsync(string group)
    {
        var settings = await _uow.Repository<AppSetting>().GetAsync(s => s.Group == group);
        return settings.ToDictionary(s => s.Key, s => s.Value);
    }
}

public class BackupService : IBackupService
{
    private readonly string _dbPath;

    public BackupService(string dbPath) => _dbPath = dbPath;

    public Task<string> CreateBackupAsync(string? backupPath = null)
    {
        var dir = backupPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BillingERP", "Backups");
        Directory.CreateDirectory(dir);
        var fileName = $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
        var fullPath = Path.Combine(dir, fileName);
        File.Copy(_dbPath, fullPath, true);
        return Task.FromResult(fullPath);
    }

    public Task RestoreBackupAsync(string backupPath)
    {
        if (!File.Exists(backupPath)) throw new FileNotFoundException("Backup file not found.", backupPath);
        File.Copy(backupPath, _dbPath, true);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<BackupInfo>> GetBackupsAsync()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BillingERP", "Backups");
        if (!Directory.Exists(dir)) return Task.FromResult<IReadOnlyList<BackupInfo>>(Array.Empty<BackupInfo>());

        var files = new DirectoryInfo(dir).GetFiles("backup_*.db")
            .Select(f => new BackupInfo
            {
                FilePath = f.FullName,
                FileName = f.Name,
                FileSizeBytes = f.Length,
                CreatedAt = f.CreationTimeUtc
            })
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
        return Task.FromResult<IReadOnlyList<BackupInfo>>(files);
    }

    public Task DeleteBackupAsync(string backupPath)
    {
        if (File.Exists(backupPath)) File.Delete(backupPath);
        return Task.CompletedTask;
    }

    public Task<bool> ScheduleAutoBackupAsync(string schedule) => Task.FromResult(true);
}

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;

    public NotificationService(IUnitOfWork uow) => _uow = uow;

    public async Task SendAsync(Notification notification)
    {
        await _uow.Repository<Notification>().AddAsync(notification);
        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Notification>> GetUnreadAsync(Guid? userId = null)
    {
        return await _uow.Repository<Notification>().GetAsync(
            n => !n.IsRead && (!userId.HasValue || n.UserId == userId.Value));
    }

    public async Task MarkAsReadAsync(Guid id)
    {
        var notification = await _uow.Repository<Notification>().GetByIdAsync(id);
        if (notification != null)
        {
            notification.IsRead = true;
            await _uow.Repository<Notification>().UpdateAsync(notification);
            await _uow.SaveChangesAsync();
        }
    }

    public async Task MarkAllAsReadAsync(Guid? userId = null)
    {
        var unread = await GetUnreadAsync(userId);
        foreach (var n in unread) n.IsRead = true;
        await _uow.Repository<Notification>().UpdateRangeAsync(unread);
        await _uow.SaveChangesAsync();
    }
}
