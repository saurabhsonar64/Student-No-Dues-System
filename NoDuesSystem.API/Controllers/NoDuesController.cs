using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoDuesSystem.Core.DTOs;
using NoDuesSystem.Core.Interfaces;
using System.Security.Claims;

namespace NoDuesSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NoDuesController : ControllerBase
{
    private readonly INoDuesService _noDuesService;

    public NoDuesController(INoDuesService noDuesService)
    {
        _noDuesService = noDuesService;
    }

    [HttpPost("requests")]
    public async Task<ActionResult<NoDuesRequestDto>> CreateRequest([FromBody] CreateNoDuesRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _noDuesService.CreateRequestAsync(userId, request);
            return CreatedAtAction(nameof(GetRequestById), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("requests/{id}")]
    public async Task<ActionResult<NoDuesRequestDto>> GetRequestById(int id)
    {
        var request = await _noDuesService.GetRequestByIdAsync(id);
        if (request == null)
        {
            return NotFound();
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
        var isDepartmentApprover = User.IsInRole("DepartmentApprover");

        // Check if user has permission to view this request
        if (!isAdmin && request.EmployeeId != userId && !isDepartmentApprover)
        {
            return Forbid();
        }

        return Ok(request);
    }

    [HttpGet("requests/number/{requestNumber}")]
    public async Task<ActionResult<NoDuesRequestDto>> GetRequestByNumber(string requestNumber)
    {
        var request = await _noDuesService.GetRequestByNumberAsync(requestNumber);
        if (request == null)
        {
            return NotFound();
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
        var isDepartmentApprover = User.IsInRole("DepartmentApprover");

        // Check if user has permission to view this request
        if (!isAdmin && request.EmployeeId != userId && !isDepartmentApprover)
        {
            return Forbid();
        }

        return Ok(request);
    }

    [HttpGet("my-requests")]
    public async Task<ActionResult<List<NoDuesRequestSummaryDto>>> GetMyRequests([FromQuery] string? status = null)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var requests = await _noDuesService.GetEmployeeRequestsAsync(userId, status);
        return Ok(requests);
    }

    [HttpGet("pending-approvals")]
    [Authorize(Roles = "DepartmentApprover,Admin,SuperAdmin")]
    public async Task<ActionResult<List<PendingApprovalDto>>> GetPendingApprovals()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var approvals = await _noDuesService.GetPendingApprovalsForUserAsync(userId);
        return Ok(approvals);
    }

    [HttpPut("requests/{requestId}/approvals/{departmentId}")]
    [Authorize(Roles = "DepartmentApprover,Admin,SuperAdmin")]
    public async Task<ActionResult> UpdateApprovalStatus(int requestId, int departmentId, [FromBody] UpdateApprovalDto approval)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        // Check if user can approve for this department
        var canApprove = await _noDuesService.CanUserApproveForDepartmentAsync(userId, departmentId);
        if (!canApprove && !User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
        {
            return Forbid("You are not authorized to approve for this department");
        }

        try
        {
            var success = await _noDuesService.UpdateApprovalStatusAsync(requestId, departmentId, userId, approval);
            if (!success)
            {
                return NotFound("Approval record not found");
            }

            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("requests/search")]
    [Authorize(Roles = "Admin,SuperAdmin,HR")]
    public async Task<ActionResult<PagedResultDto<NoDuesRequestDto>>> SearchRequests([FromBody] SearchRequestsDto searchRequest)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await _noDuesService.SearchRequestsAsync(searchRequest);
        return Ok(result);
    }

    [HttpGet("dashboard/stats")]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");

        var stats = await _noDuesService.GetDashboardStatsAsync(userId, isAdmin);
        return Ok(stats);
    }

    [HttpPut("requests/{requestId}/cancel")]
    public async Task<ActionResult> CancelRequest(int requestId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var success = await _noDuesService.CancelRequestAsync(requestId, userId);
        if (!success)
        {
            return BadRequest("Cannot cancel this request");
        }

        return Ok();
    }

    [HttpGet("requests/status/{status}")]
    [Authorize(Roles = "Admin,SuperAdmin,HR")]
    public async Task<ActionResult<List<NoDuesRequestDto>>> GetRequestsByStatus(string status)
    {
        var requests = await _noDuesService.GetRequestsByStatusAsync(status);
        return Ok(requests);
    }
}
