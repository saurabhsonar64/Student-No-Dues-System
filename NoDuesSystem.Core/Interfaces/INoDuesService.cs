using NoDuesSystem.Core.DTOs;

namespace NoDuesSystem.Core.Interfaces;

public interface INoDuesService
{
    Task<NoDuesRequestDto> CreateRequestAsync(string employeeId, CreateNoDuesRequestDto request);
    Task<NoDuesRequestDto?> GetRequestByIdAsync(int requestId);
    Task<NoDuesRequestDto?> GetRequestByNumberAsync(string requestNumber);
    Task<List<NoDuesRequestSummaryDto>> GetEmployeeRequestsAsync(string employeeId, string? status = null);
    Task<List<PendingApprovalDto>> GetPendingApprovalsForUserAsync(string userId);
    Task<bool> UpdateApprovalStatusAsync(int requestId, int departmentId, string approvedBy, UpdateApprovalDto approval);
    Task<PagedResultDto<NoDuesRequestDto>> SearchRequestsAsync(SearchRequestsDto searchRequest);
    Task<DashboardStatsDto> GetDashboardStatsAsync(string? userId = null, bool isAdmin = false);
    Task<bool> CancelRequestAsync(int requestId, string userId);
    Task<List<NoDuesRequestDto>> GetRequestsByStatusAsync(string status);
    Task<bool> CanUserApproveForDepartmentAsync(string userId, int departmentId);
}
