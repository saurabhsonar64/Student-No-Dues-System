using Microsoft.AspNetCore.Identity;

namespace NoDuesSystem.Core.Entities;

public class User : IdentityUser
{
    public string EmployeeId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? Designation { get; set; }
    public DateTime? JoiningDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public virtual ICollection<NoDuesRequest> NoDuesRequests { get; set; } = new List<NoDuesRequest>();
    public virtual ICollection<Department> ManagedDepartments { get; set; } = new List<Department>();
    public virtual ICollection<NoDuesApproval> Approvals { get; set; } = new List<NoDuesApproval>();
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public virtual ICollection<AuditTrail> AuditTrails { get; set; } = new List<AuditTrail>();

    // Computed Properties
    public string FullName => $"{FirstName} {LastName}".Trim();
}
