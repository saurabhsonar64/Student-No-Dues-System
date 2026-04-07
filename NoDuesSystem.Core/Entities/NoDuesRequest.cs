using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Core.Entities;

public class NoDuesRequest
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
    public DateTime? LastWorkingDate { get; set; }
    public string? Reason { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public string? OverallRemarks { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public virtual User Employee { get; set; } = null!;
    public virtual ICollection<NoDuesApproval> Approvals { get; set; } = new List<NoDuesApproval>();

    // Computed Properties
    public decimal CompletionPercentage
    {
        get
        {
            if (!Approvals.Any()) return 0;
            var approvedCount = Approvals.Count(a => a.Status == ApprovalStatus.Approved);
            return (decimal)approvedCount / Approvals.Count * 100;
        }
    }

    public bool IsCompleted => Status == RequestStatus.Approved || Status == RequestStatus.Rejected;
    
    public int DaysPending => (DateTime.UtcNow - RequestDate).Days;
}
