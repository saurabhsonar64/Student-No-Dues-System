using Microsoft.EntityFrameworkCore;
using NoDuesSystem.Core.DTOs;
using NoDuesSystem.Core.Entities;
using NoDuesSystem.Core.Enums;
using NoDuesSystem.Core.Interfaces;
using NoDuesSystem.Infrastructure.Data;

namespace NoDuesSystem.Infrastructure.Services;

public class NoDuesService : INoDuesService
{
    private readonly NoDuesDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;

    public NoDuesService(
        NoDuesDbContext context,
        INotificationService notificationService,
        IEmailService emailService)
    {
        _context = context;
        _notificationService = notificationService;
        _emailService = emailService;
    }

    public async Task<NoDuesRequestDto> CreateRequestAsync(string employeeId, CreateNoDuesRequestDto request)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Generate Request Number
            var requestNumber = await GenerateRequestNumberAsync();

            // Create the request
            var noDuesRequest = new NoDuesRequest
            {
                RequestNumber = requestNumber,
                EmployeeId = employeeId,
                LastWorkingDate = request.LastWorkingDate,
                Reason = request.Reason,
                Status = RequestStatus.Pending
            };

            _context.NoDuesRequests.Add(noDuesRequest);
            await _context.SaveChangesAsync();

            // Create approval records for all active departments
            var activeDepartments = await _context.Departments
                .Where(d => d.IsActive)
                .OrderBy(d => d.SortOrder)
                .ToListAsync();

            foreach (var department in activeDepartments)
            {
                var approval = new NoDuesApproval
                {
                    RequestId = noDuesRequest.Id,
                    DepartmentId = department.Id,
                    Status = ApprovalStatus.Pending,
                    IsRequired = department.IsRequired
                };

                _context.NoDuesApprovals.Add(approval);
            }

            // Update request status to InProgress
            noDuesRequest.Status = RequestStatus.InProgress;
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            // Send notifications
            var employee = await _context.Users.FindAsync(employeeId);
            if (employee != null)
            {
                await _notificationService.CreateNotificationAsync(
                    employeeId,
                    "No Dues Request Submitted",
                    $"Your no dues request {requestNumber} has been submitted successfully.",
                    NotificationType.Success,
                    "NoDuesRequest",
                    noDuesRequest.Id.ToString()
                );

                await _emailService.SendNoDuesRequestCreatedNotificationAsync(employee.Email!, requestNumber);

                // Notify department approvers
                foreach (var department in activeDepartments.Where(d => !string.IsNullOrEmpty(d.ApproverUserId)))
                {
                    await _notificationService.CreateNotificationAsync(
                        department.ApproverUserId!,
                        "Approval Required",
                        $"No dues request {requestNumber} from {employee.FullName} requires your approval.",
                        NotificationType.Info,
                        "NoDuesRequest",
                        noDuesRequest.Id.ToString()
                    );

                    var approver = await _context.Users.FindAsync(department.ApproverUserId);
                    if (approver != null)
                    {
                        await _emailService.SendApprovalRequestNotificationAsync(
                            approver.Email!,
                            employee.FullName,
                            requestNumber,
                            department.Name
                        );
                    }
                }
            }

            return await GetRequestByIdAsync(noDuesRequest.Id) ?? throw new InvalidOperationException("Failed to retrieve created request");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<NoDuesRequestDto?> GetRequestByIdAsync(int requestId)
    {
        var request = await _context.NoDuesRequests
            .Include(r => r.Employee)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Department)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Approver)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        return request != null ? MapToRequestDto(request) : null;
    }

    public async Task<NoDuesRequestDto?> GetRequestByNumberAsync(string requestNumber)
    {
        var request = await _context.NoDuesRequests
            .Include(r => r.Employee)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Department)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Approver)
            .FirstOrDefaultAsync(r => r.RequestNumber == requestNumber);

        return request != null ? MapToRequestDto(request) : null;
    }

    public async Task<List<NoDuesRequestSummaryDto>> GetEmployeeRequestsAsync(string employeeId, string? status = null)
    {
        var query = _context.NoDuesRequests
            .Include(r => r.Approvals)
            .Where(r => r.EmployeeId == employeeId);

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<RequestStatus>(status, out var requestStatus))
        {
            query = query.Where(r => r.Status == requestStatus);
        }

        var requests = await query
            .OrderByDescending(r => r.RequestDate)
            .ToListAsync();

        return requests.Select(MapToRequestSummaryDto).ToList();
    }

    public async Task<List<PendingApprovalDto>> GetPendingApprovalsForUserAsync(string userId)
    {
        var pendingApprovals = await _context.NoDuesApprovals
            .Include(a => a.Request)
                .ThenInclude(r => r.Employee)
            .Include(a => a.Department)
            .Where(a => a.Department.ApproverUserId == userId &&
                       a.Status == ApprovalStatus.Pending &&
                       a.Request.Status == RequestStatus.InProgress)
            .OrderBy(a => a.Request.RequestDate)
            .ToListAsync();

        return pendingApprovals.Select(MapToPendingApprovalDto).ToList();
    }

    public async Task<bool> UpdateApprovalStatusAsync(int requestId, int departmentId, string approvedBy, UpdateApprovalDto approval)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var approvalRecord = await _context.NoDuesApprovals
                .Include(a => a.Request)
                    .ThenInclude(r => r.Employee)
                .Include(a => a.Department)
                .FirstOrDefaultAsync(a => a.RequestId == requestId && a.DepartmentId == departmentId);

            if (approvalRecord == null) return false;

            // Update approval status
            approvalRecord.Status = approval.Status;
            approvalRecord.ApprovedBy = approvedBy;
            approvalRecord.ApprovedAt = DateTime.UtcNow;
            approvalRecord.Remarks = approval.Remarks;

            // Check if all required approvals are complete
            var allApprovals = await _context.NoDuesApprovals
                .Where(a => a.RequestId == requestId)
                .ToListAsync();

            var pendingRequired = allApprovals.Count(a => a.Status == ApprovalStatus.Pending && a.IsRequired);
            var hasRejected = allApprovals.Any(a => a.Status == ApprovalStatus.Rejected);

            // Update overall request status
            var request = approvalRecord.Request;
            if (hasRejected)
            {
                request.Status = RequestStatus.Rejected;
                request.CompletedAt = DateTime.UtcNow;
            }
            else if (pendingRequired == 0)
            {
                request.Status = RequestStatus.Approved;
                request.CompletedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Send notifications
            var employee = request.Employee;
            var department = approvalRecord.Department;
            var approver = await _context.Users.FindAsync(approvedBy);

            await _notificationService.CreateNotificationAsync(
                employee.Id,
                $"Approval {approval.Status}",
                $"Your no dues request {request.RequestNumber} has been {approval.Status.ToString().ToLower()} by {department.Name}.",
                approval.Status == ApprovalStatus.Approved ? NotificationType.Success : NotificationType.Warning,
                "NoDuesRequest",
                requestId.ToString()
            );

            await _emailService.SendApprovalStatusNotificationAsync(
                employee.Email!,
                request.RequestNumber,
                department.Name,
                approval.Status.ToString(),
                approval.Remarks
            );

            // If request is completed, send final notification
            if (request.IsCompleted)
            {
                await _notificationService.CreateNotificationAsync(
                    employee.Id,
                    "No Dues Request Completed",
                    $"Your no dues request {request.RequestNumber} has been {request.Status.ToString().ToLower()}.",
                    request.Status == RequestStatus.Approved ? NotificationType.Success : NotificationType.Error,
                    "NoDuesRequest",
                    requestId.ToString()
                );

                await _emailService.SendRequestCompletedNotificationAsync(
                    employee.Email!,
                    request.RequestNumber,
                    request.Status.ToString()
                );
            }

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PagedResultDto<NoDuesRequestDto>> SearchRequestsAsync(SearchRequestsDto searchRequest)
    {
        var query = _context.NoDuesRequests
            .Include(r => r.Employee)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Department)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Approver)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(searchRequest.SearchTerm))
        {
            query = query.Where(r => r.RequestNumber.Contains(searchRequest.SearchTerm) ||
                                   r.Employee.FirstName.Contains(searchRequest.SearchTerm) ||
                                   r.Employee.LastName.Contains(searchRequest.SearchTerm) ||
                                   r.Employee.EmployeeId.Contains(searchRequest.SearchTerm));
        }

        if (searchRequest.Status.HasValue)
        {
            query = query.Where(r => r.Status == searchRequest.Status.Value);
        }

        if (searchRequest.DepartmentId.HasValue)
        {
            query = query.Where(r => r.Approvals.Any(a => a.DepartmentId == searchRequest.DepartmentId.Value));
        }

        if (searchRequest.FromDate.HasValue)
        {
            query = query.Where(r => r.RequestDate >= searchRequest.FromDate.Value);
        }

        if (searchRequest.ToDate.HasValue)
        {
            query = query.Where(r => r.RequestDate <= searchRequest.ToDate.Value);
        }

        var totalRecords = await query.CountAsync();

        var requests = await query
            .OrderByDescending(r => r.RequestDate)
            .Skip((searchRequest.PageNumber - 1) * searchRequest.PageSize)
            .Take(searchRequest.PageSize)
            .ToListAsync();

        return new PagedResultDto<NoDuesRequestDto>
        {
            Items = requests.Select(MapToRequestDto).ToList(),
            TotalRecords = totalRecords,
            PageNumber = searchRequest.PageNumber,
            PageSize = searchRequest.PageSize
        };
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(string? userId = null, bool isAdmin = false)
    {
        var stats = new DashboardStatsDto();

        if (isAdmin)
        {
            stats.TotalRequests = await _context.NoDuesRequests.CountAsync();
            stats.PendingRequests = await _context.NoDuesRequests
                .CountAsync(r => r.Status == RequestStatus.Pending || r.Status == RequestStatus.InProgress);
            stats.ApprovedRequests = await _context.NoDuesRequests
                .CountAsync(r => r.Status == RequestStatus.Approved);
            stats.RejectedRequests = await _context.NoDuesRequests
                .CountAsync(r => r.Status == RequestStatus.Rejected);
            stats.ActiveEmployees = await _context.Users.CountAsync(u => u.IsActive);
        }
        else if (!string.IsNullOrEmpty(userId))
        {
            stats.MyRequests = await _context.NoDuesRequests
                .CountAsync(r => r.EmployeeId == userId);
            stats.PendingApprovals = await _context.NoDuesApprovals
                .Include(a => a.Department)
                .Include(a => a.Request)
                .CountAsync(a => a.Department.ApproverUserId == userId &&
                               a.Status == ApprovalStatus.Pending &&
                               a.Request.Status == RequestStatus.InProgress);
        }

        return stats;
    }

    public async Task<bool> CancelRequestAsync(int requestId, string userId)
    {
        var request = await _context.NoDuesRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.EmployeeId == userId);

        if (request == null || request.IsCompleted) return false;

        request.Status = RequestStatus.Cancelled;
        request.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _notificationService.CreateNotificationAsync(
            userId,
            "Request Cancelled",
            $"Your no dues request {request.RequestNumber} has been cancelled.",
            NotificationType.Info,
            "NoDuesRequest",
            requestId.ToString()
        );

        return true;
    }

    public async Task<List<NoDuesRequestDto>> GetRequestsByStatusAsync(string status)
    {
        if (!Enum.TryParse<RequestStatus>(status, out var requestStatus))
            return new List<NoDuesRequestDto>();

        var requests = await _context.NoDuesRequests
            .Include(r => r.Employee)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Department)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Approver)
            .Where(r => r.Status == requestStatus)
            .OrderByDescending(r => r.RequestDate)
            .ToListAsync();

        return requests.Select(MapToRequestDto).ToList();
    }

    public async Task<bool> CanUserApproveForDepartmentAsync(string userId, int departmentId)
    {
        var department = await _context.Departments
            .FirstOrDefaultAsync(d => d.Id == departmentId && d.ApproverUserId == userId);

        return department != null;
    }

    private async Task<string> GenerateRequestNumberAsync()
    {
        var prefix = "ND";
        var year = DateTime.UtcNow.Year;
        var lastRequest = await _context.NoDuesRequests
            .Where(r => r.RequestNumber.StartsWith($"{prefix}{year}"))
            .OrderByDescending(r => r.RequestNumber)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastRequest != null)
        {
            var numberPart = lastRequest.RequestNumber.Substring(6); // Remove "ND2024" part
            if (int.TryParse(numberPart, out var lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }

        return $"{prefix}{year}{nextNumber:D3}";
    }

    private static NoDuesRequestDto MapToRequestDto(NoDuesRequest request)
    {
        return new NoDuesRequestDto
        {
            Id = request.Id,
            RequestNumber = request.RequestNumber,
            EmployeeId = request.EmployeeId,
            EmployeeCode = request.Employee.EmployeeId,
            EmployeeName = request.Employee.FullName,
            EmployeeEmail = request.Employee.Email!,
            EmployeeDepartment = request.Employee.Department,
            EmployeeDesignation = request.Employee.Designation,
            RequestDate = request.RequestDate,
            LastWorkingDate = request.LastWorkingDate,
            Reason = request.Reason,
            Status = request.Status,
            OverallRemarks = request.OverallRemarks,
            CompletedAt = request.CompletedAt,
            CreatedAt = request.CreatedAt,
            UpdatedAt = request.UpdatedAt,
            CompletionPercentage = request.CompletionPercentage,
            DaysPending = request.DaysPending,
            Approvals = request.Approvals.OrderBy(a => a.Department.SortOrder).Select(MapToApprovalDto).ToList()
        };
    }

    private static NoDuesApprovalDto MapToApprovalDto(NoDuesApproval approval)
    {
        return new NoDuesApprovalDto
        {
            Id = approval.Id,
            RequestId = approval.RequestId,
            DepartmentId = approval.DepartmentId,
            DepartmentName = approval.Department.Name,
            DepartmentCode = approval.Department.Code,
            DepartmentDescription = approval.Department.Description,
            Status = approval.Status,
            ApprovedBy = approval.ApprovedBy,
            ApproverName = approval.Approver?.FullName,
            ApprovedAt = approval.ApprovedAt,
            Remarks = approval.Remarks,
            IsRequired = approval.IsRequired,
            SortOrder = approval.Department.SortOrder,
            CreatedAt = approval.CreatedAt,
            UpdatedAt = approval.UpdatedAt,
            DaysPending = approval.DaysPending
        };
    }

    private static NoDuesRequestSummaryDto MapToRequestSummaryDto(NoDuesRequest request)
    {
        var totalDepartments = request.Approvals.Count;
        var approvedCount = request.Approvals.Count(a => a.Status == ApprovalStatus.Approved);
        var rejectedCount = request.Approvals.Count(a => a.Status == ApprovalStatus.Rejected);
        var pendingCount = request.Approvals.Count(a => a.Status == ApprovalStatus.Pending);

        return new NoDuesRequestSummaryDto
        {
            Id = request.Id,
            RequestNumber = request.RequestNumber,
            RequestDate = request.RequestDate,
            LastWorkingDate = request.LastWorkingDate,
            Reason = request.Reason,
            Status = request.Status,
            CompletedAt = request.CompletedAt,
            TotalDepartments = totalDepartments,
            ApprovedCount = approvedCount,
            RejectedCount = rejectedCount,
            PendingCount = pendingCount,
            CompletionPercentage = totalDepartments > 0 ? (decimal)approvedCount / totalDepartments * 100 : 0
        };
    }

    private static PendingApprovalDto MapToPendingApprovalDto(NoDuesApproval approval)
    {
        return new PendingApprovalDto
        {
            RequestId = approval.RequestId,
            RequestNumber = approval.Request.RequestNumber,
            EmployeeCode = approval.Request.Employee.EmployeeId,
            EmployeeName = approval.Request.Employee.FullName,
            EmployeeDepartment = approval.Request.Employee.Department,
            RequestDate = approval.Request.RequestDate,
            LastWorkingDate = approval.Request.LastWorkingDate,
            Reason = approval.Request.Reason,
            DepartmentName = approval.Department.Name,
            DepartmentCode = approval.Department.Code,
            ApprovalId = approval.Id,
            Status = approval.Status,
            IsRequired = approval.IsRequired,
            DaysPending = approval.DaysPending
        };
    }
}
