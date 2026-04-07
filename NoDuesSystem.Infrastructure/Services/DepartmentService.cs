using Microsoft.EntityFrameworkCore;
using NoDuesSystem.Core.DTOs;
using NoDuesSystem.Core.Entities;
using NoDuesSystem.Core.Interfaces;
using NoDuesSystem.Infrastructure.Data;

namespace NoDuesSystem.Infrastructure.Services;

public class DepartmentService : IDepartmentService
{
    private readonly NoDuesDbContext _context;

    public DepartmentService(NoDuesDbContext context)
    {
        _context = context;
    }

    public async Task<List<DepartmentDto>> GetAllDepartmentsAsync()
    {
        var departments = await _context.Departments
            .Include(d => d.Approver)
            .OrderBy(d => d.SortOrder)
            .ThenBy(d => d.Name)
            .ToListAsync();

        return departments.Select(MapToDepartmentDto).ToList();
    }

    public async Task<List<DepartmentDto>> GetActiveDepartmentsAsync()
    {
        var departments = await _context.Departments
            .Include(d => d.Approver)
            .Where(d => d.IsActive)
            .OrderBy(d => d.SortOrder)
            .ThenBy(d => d.Name)
            .ToListAsync();

        return departments.Select(MapToDepartmentDto).ToList();
    }

    public async Task<DepartmentDto?> GetDepartmentByIdAsync(int id)
    {
        var department = await _context.Departments
            .Include(d => d.Approver)
            .FirstOrDefaultAsync(d => d.Id == id);

        return department != null ? MapToDepartmentDto(department) : null;
    }

    public async Task<DepartmentDto?> GetDepartmentByCodeAsync(string code)
    {
        var department = await _context.Departments
            .Include(d => d.Approver)
            .FirstOrDefaultAsync(d => d.Code == code);

        return department != null ? MapToDepartmentDto(department) : null;
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentDto departmentDto)
    {
        // Check if department with same name or code already exists
        var existingDepartment = await _context.Departments
            .FirstOrDefaultAsync(d => d.Name == departmentDto.Name || d.Code == departmentDto.Code);

        if (existingDepartment != null)
        {
            throw new InvalidOperationException("Department with the same name or code already exists.");
        }

        // Validate approver if provided
        if (!string.IsNullOrEmpty(departmentDto.ApproverUserId))
        {
            var approverExists = await _context.Users
                .AnyAsync(u => u.Id == departmentDto.ApproverUserId && u.IsActive);

            if (!approverExists)
            {
                throw new InvalidOperationException("Invalid approver user ID.");
            }
        }

        var department = new Department
        {
            Name = departmentDto.Name,
            Code = departmentDto.Code.ToUpper(),
            Description = departmentDto.Description,
            ApproverUserId = departmentDto.ApproverUserId,
            IsRequired = departmentDto.IsRequired,
            SortOrder = departmentDto.SortOrder,
            IsActive = true
        };

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        return await GetDepartmentByIdAsync(department.Id) ?? throw new InvalidOperationException("Failed to retrieve created department");
    }

    public async Task<DepartmentDto?> UpdateDepartmentAsync(int id, UpdateDepartmentDto departmentDto)
    {
        var department = await _context.Departments.FindAsync(id);
        if (department == null) return null;

        // Check if another department with same name exists
        var existingDepartment = await _context.Departments
            .FirstOrDefaultAsync(d => d.Id != id && d.Name == departmentDto.Name);

        if (existingDepartment != null)
        {
            throw new InvalidOperationException("Department with the same name already exists.");
        }

        // Validate approver if provided
        if (!string.IsNullOrEmpty(departmentDto.ApproverUserId))
        {
            var approverExists = await _context.Users
                .AnyAsync(u => u.Id == departmentDto.ApproverUserId && u.IsActive);

            if (!approverExists)
            {
                throw new InvalidOperationException("Invalid approver user ID.");
            }
        }

        department.Name = departmentDto.Name;
        department.Description = departmentDto.Description;
        department.ApproverUserId = departmentDto.ApproverUserId;
        department.IsActive = departmentDto.IsActive;
        department.IsRequired = departmentDto.IsRequired;
        department.SortOrder = departmentDto.SortOrder;

        await _context.SaveChangesAsync();

        return await GetDepartmentByIdAsync(id);
    }

    public async Task<bool> DeleteDepartmentAsync(int id)
    {
        var department = await _context.Departments.FindAsync(id);
        if (department == null) return false;

        // Check if department has any associated approvals
        var hasApprovals = await _context.NoDuesApprovals
            .AnyAsync(a => a.DepartmentId == id);

        if (hasApprovals)
        {
            throw new InvalidOperationException("Cannot delete department that has associated no dues approvals.");
        }

        _context.Departments.Remove(department);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> SetDepartmentActiveStatusAsync(int id, bool isActive)
    {
        var department = await _context.Departments.FindAsync(id);
        if (department == null) return false;

        department.IsActive = isActive;
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<List<UserDto>> GetDepartmentApproversAsync()
    {
        var approvers = await _context.Users
            .Where(u => u.IsActive && u.ManagedDepartments.Any())
            .Select(u => new UserDto
            {
                Id = u.Id,
                EmployeeId = u.EmployeeId,
                FirstName = u.FirstName,
                LastName = u.LastName,
                FullName = u.FirstName + " " + u.LastName,
                Email = u.Email!,
                Department = u.Department,
                Designation = u.Designation,
                IsActive = u.IsActive
            })
            .ToListAsync();

        return approvers;
    }

    private static DepartmentDto MapToDepartmentDto(Department department)
    {
        return new DepartmentDto
        {
            Id = department.Id,
            Name = department.Name,
            Code = department.Code,
            Description = department.Description,
            ApproverUserId = department.ApproverUserId,
            ApproverName = department.Approver?.FullName,
            IsActive = department.IsActive,
            IsRequired = department.IsRequired,
            SortOrder = department.SortOrder,
            CreatedAt = department.CreatedAt,
            UpdatedAt = department.UpdatedAt
        };
    }
}
