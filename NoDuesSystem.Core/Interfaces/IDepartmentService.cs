using NoDuesSystem.Core.DTOs;

namespace NoDuesSystem.Core.Interfaces;

public interface IDepartmentService
{
    Task<List<DepartmentDto>> GetAllDepartmentsAsync();
    Task<List<DepartmentDto>> GetActiveDepartmentsAsync();
    Task<DepartmentDto?> GetDepartmentByIdAsync(int id);
    Task<DepartmentDto?> GetDepartmentByCodeAsync(string code);
    Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentDto department);
    Task<DepartmentDto?> UpdateDepartmentAsync(int id, UpdateDepartmentDto department);
    Task<bool> DeleteDepartmentAsync(int id);
    Task<bool> SetDepartmentActiveStatusAsync(int id, bool isActive);
    Task<List<UserDto>> GetDepartmentApproversAsync();
}
