using BillingERP.Core.Entities;

namespace BillingERP.Core.Interfaces;

public interface IUserService
{
    Task<User?> AuthenticateAsync(string username, string password);
    Task<User?> AuthenticateByPinAsync(string pin);
    Task<User?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<User>> GetAllAsync();
    Task<User> CreateAsync(User user, string password);
    Task UpdateAsync(User user);
    Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task DeactivateAsync(Guid id);
    Task<bool> ValidatePermissionAsync(Guid userId, string permission);
}

public interface ISubscriptionService
{
    Task<Subscription?> GetCurrentAsync();
    Task<bool> ActivateAsync(string licenseKey);
    Task<bool> ValidateAsync();
    Task<bool> CanPerformActionAsync(string action);
    Task<int> GetRemainingInvoicesAsync();
    Task UpdateSubscriptionAsync(Subscription subscription);
}

public interface ISyncService
{
    Task<bool> SyncToCloudAsync();
    Task<bool> SyncFromCloudAsync();
    Task<IReadOnlyList<SyncLog>> GetPendingSyncAsync();
    Task MarkAsSyncedAsync(Guid syncLogId);
    Task LogSyncAsync(string entityType, Guid entityId, string action, string? payload);
    Task<DateTime?> GetLastSyncTimeAsync();
    Task<bool> IsCloudAvailableAsync();
}

public interface IStoreProfileService
{
    Task<StoreProfile?> GetAsync();
    Task<StoreProfile> SaveAsync(StoreProfile profile);
    Task<string> GetNextInvoiceNumberAsync();
    Task IncrementInvoiceCounterAsync();
}

public interface IBackupService
{
    Task<string> CreateBackupAsync(string? backupPath = null);
    Task RestoreBackupAsync(string backupPath);
    Task<IReadOnlyList<BackupInfo>> GetBackupsAsync();
    Task DeleteBackupAsync(string backupPath);
    Task<bool> ScheduleAutoBackupAsync(string schedule);
}

public class BackupInfo
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public interface IAppSettingService
{
    Task<string?> GetAsync(string key);
    Task<T?> GetAsync<T>(string key) where T : struct;
    Task SetAsync(string key, string value, string? group = null, string? description = null);
    Task<Dictionary<string, string>> GetByGroupAsync(string group);
}

public interface INotificationService
{
    Task SendAsync(Notification notification);
    Task<IReadOnlyList<Notification>> GetUnreadAsync(Guid? userId = null);
    Task MarkAsReadAsync(Guid id);
    Task MarkAllAsReadAsync(Guid? userId = null);
}
