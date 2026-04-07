using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Core.Entities;

public class EmailQueue
{
    public long Id { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string? CcEmail { get; set; }
    public string? BccEmail { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsHtml { get; set; } = true;
    public EmailPriority Priority { get; set; } = EmailPriority.Normal;
    public EmailStatus Status { get; set; } = EmailStatus.Pending;
    public int AttemptCount { get; set; } = 0;
    public int MaxAttempts { get; set; } = 3;
    public string? ErrorMessage { get; set; }
    public DateTime ScheduledAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed Properties
    public bool CanRetry => AttemptCount < MaxAttempts && Status == EmailStatus.Failed;
    public bool IsExpired => DateTime.UtcNow > ScheduledAt.AddDays(7); // Expire after 7 days
}
