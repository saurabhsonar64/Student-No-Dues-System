using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoDuesSystem.Core.DTOs;
using NoDuesSystem.Core.Interfaces;

namespace NoDuesSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DepartmentController : ControllerBase
{
    private readonly IDepartmentService _departmentService;

    public DepartmentController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<DepartmentDto>>> GetAllDepartments()
    {
        var departments = await _departmentService.GetAllDepartmentsAsync();
        return Ok(departments);
    }

    [HttpGet("active")]
    public async Task<ActionResult<List<DepartmentDto>>> GetActiveDepartments()
    {
        var departments = await _departmentService.GetActiveDepartmentsAsync();
        return Ok(departments);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DepartmentDto>> GetDepartmentById(int id)
    {
        var department = await _departmentService.GetDepartmentByIdAsync(id);
        if (department == null)
        {
            return NotFound();
        }

        return Ok(department);
    }

    [HttpGet("code/{code}")]
    public async Task<ActionResult<DepartmentDto>> GetDepartmentByCode(string code)
    {
        var department = await _departmentService.GetDepartmentByCodeAsync(code);
        if (department == null)
        {
            return NotFound();
        }

        return Ok(department);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<DepartmentDto>> CreateDepartment([FromBody] CreateDepartmentDto department)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _departmentService.CreateDepartmentAsync(department);
            return CreatedAtAction(nameof(GetDepartmentById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<DepartmentDto>> UpdateDepartment(int id, [FromBody] UpdateDepartmentDto department)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _departmentService.UpdateDepartmentAsync(id, department);
            if (result == null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult> DeleteDepartment(int id)
    {
        try
        {
            var success = await _departmentService.DeleteDepartmentAsync(id);
            if (!success)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult> SetDepartmentActiveStatus(int id, [FromBody] bool isActive)
    {
        var success = await _departmentService.SetDepartmentActiveStatusAsync(id, isActive);
        if (!success)
        {
            return NotFound();
        }

        return Ok();
    }

    [HttpGet("approvers")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<List<UserDto>>> GetDepartmentApprovers()
    {
        var approvers = await _departmentService.GetDepartmentApproversAsync();
        return Ok(approvers);
    }
}
