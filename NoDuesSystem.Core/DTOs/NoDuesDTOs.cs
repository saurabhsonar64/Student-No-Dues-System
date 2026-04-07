using System.ComponentModel.DataAnnotations;
using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Core.DTOs;

public class CreateNoDuesRequestDto
{
    [Required]
    public DateTime LastWorkingDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class NoDuesRequestDto
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string? EmployeeDepartment { get; set; }
    public string? EmployeeDesignation { get; set; }
    public DateTime RequestDate { get; set; }
    public DateTime? LastWorkingDate { get; set; }
    public string? Reason { get; set; }
    public RequestStatus Status { get; set; }
    public string? OverallRemarks { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public decimal CompletionPercentage { get; set; }
    public int DaysPending { get; set; }
    public List<NoDuesApprovalDto> Approvals { get; set; } = new();
}

public class NoDuesApprovalDto
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string? DepartmentDescription { get; set; }
    public ApprovalStatus Status { get; set; }
    public string? ApprovedBy { get; set; }
    public string? ApproverName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int DaysPending { get; set; }
}

public class UpdateApprovalDto
{
    [Required]
    public ApprovalStatus Status { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }
}

public class NoDuesRequestSummaryDto
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public DateTime? LastWorkingDate { get; set; }
    public string? Reason { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TotalDepartments { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public int PendingCount { get; set; }
    public decimal CompletionPercentage { get; set; }
}

public class PendingApprovalDto
{
    public int RequestId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeDepartment { get; set; }
    public DateTime RequestDate { get; set; }
    public DateTime? LastWorkingDate { get; set; }
    public string? Reason { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public int ApprovalId { get; set; }
    public ApprovalStatus Status { get; set; }
    public bool IsRequired { get; set; }
    public int DaysPending { get; set; }
}

public class DashboardStatsDto
{
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }
    public int MyRequests { get; set; }
    public int PendingApprovals { get; set; }
    public int ActiveEmployees { get; set; }
}

public class SearchRequestsDto
{
    public string? SearchTerm { get; set; }
    public RequestStatus? Status { get; set; }
    public int? DepartmentId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalRecords { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalRecords / PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}
