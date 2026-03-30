using BillingERP.Core.Enums;

namespace BillingERP.Core.Entities;

public class Subscription : BaseEntity
{
    public string LicenseKey { get; set; } = string.Empty;
    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Free;
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Trial;
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiryDate { get; set; }
    public int MaxUsers { get; set; } = 1;
    public int MaxProducts { get; set; } = 100;
    public int MaxInvoicesPerMonth { get; set; } = 50;
    public int MaxWarehouses { get; set; } = 1;
    public bool CloudSyncEnabled { get; set; }
    public bool AdvancedReportsEnabled { get; set; }
    public bool MultiStoreEnabled { get; set; }
    public bool APIAccessEnabled { get; set; }
    public string? ActivatedMachineId { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public decimal AmountPaid { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime? LastChecked { get; set; }
}

public class SyncLog : BaseEntity
{
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Payload { get; set; }
    public SyncStatus Status { get; set; } = SyncStatus.Pending;
    public DateTime? SyncedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
}

public class AuditLog : BaseEntity
{
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string? IPAddress { get; set; }
}

public class AppSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Group { get; set; }
    public string DataType { get; set; } = "string";
}

public class Notification : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "Info";
    public bool IsRead { get; set; }
    public Guid? UserId { get; set; }
    public string? ActionUrl { get; set; }
}
