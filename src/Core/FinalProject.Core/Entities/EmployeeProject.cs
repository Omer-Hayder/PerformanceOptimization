namespace FinalProject.Core.Entities;

public class EmployeeProject
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string? Role { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
