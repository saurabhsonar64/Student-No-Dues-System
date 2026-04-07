using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Core.Entities;

public class NoDuesApproval
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public int DepartmentId { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
    public bool IsRequired { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public virtual NoDuesRequest Request { get; set; } = null!;
    public virtual Department Department { get; set; } = null!;
    public virtual User? Approver { get; set; }

    // Computed Properties
    public bool IsPending => Status == ApprovalStatus.Pending;
    public bool IsApproved => Status == ApprovalStatus.Approved;
    public bool IsRejected => Status == ApprovalStatus.Rejected;
    public int DaysPending => ApprovedAt.HasValue ? 0 : (DateTime.UtcNow - CreatedAt).Days;
}
