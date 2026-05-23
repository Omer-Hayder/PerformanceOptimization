namespace FinalProject.Api.DTOs;

public record EmployeeResponse(
    int Id,
    string Name,
    string Email,
    string? Phone,
    decimal Salary,
    string DepartmentName,
    DateTime CreatedAt
);

public record CreateEmployeeRequest(
    string Name,
    string Email,
    string? Phone,
    decimal Salary,
    int DepartmentId
);

public record UpdateEmployeeRequest(
    string Name,
    string Email,
    string? Phone,
    decimal Salary,
    int DepartmentId
);

public record EmployeeDetailsResponse(
    int Id,
    string Name,
    string Email,
    string? Phone,
    decimal Salary,
    string DepartmentName,
    DateTime CreatedAt,
    IReadOnlyList<ProjectBrief> Projects
);

public record ProjectBrief(int Id, string Name, string? Role);

public record EmployeeBrief(int Id, string Name, string? Role);

public record ProjectResponse(
    int Id,
    string Name,
    string? Description,
    DateTime? Deadline,
    int MemberCount,
    DateTime CreatedAt
);

public record ProjectDetailsResponse(
    int Id,
    string Name,
    string? Description,
    DateTime? Deadline,
    IReadOnlyList<EmployeeBrief> Members,
    DateTime CreatedAt
);

public record CreateProjectRequest(string Name, string? Description, DateTime? Deadline);

public record UpdateProjectRequest(string Name, string? Description, DateTime? Deadline);

public record AssignRoleRequest(string? Role);
