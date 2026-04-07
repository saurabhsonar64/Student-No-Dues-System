using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Core.Entities;

public class Notification
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; } = NotificationType.Info;
    public bool IsRead { get; set; } = false;
    public string? RelatedEntityType { get; set; }
    public string? RelatedEntityId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }

    // Navigation Properties
    public virtual User User { get; set; } = null!;

    // Computed Properties
    public bool IsUnread => !IsRead;
    public TimeSpan Age => DateTime.UtcNow - CreatedAt;
}
