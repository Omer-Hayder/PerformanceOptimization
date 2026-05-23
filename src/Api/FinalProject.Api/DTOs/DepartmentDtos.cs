namespace FinalProject.Api.DTOs;

public record DepartmentResponse(
    int Id,
    string Name,
    string? Description,
    int EmployeeCount,
    DateTime CreatedAt
);

public record CreateDepartmentRequest(string Name, string? Description);

public record UpdateDepartmentRequest(string Name, string? Description);
