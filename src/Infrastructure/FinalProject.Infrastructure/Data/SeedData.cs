using FinalProject.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Infrastructure.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.Departments.AnyAsync()) return;

        var departments = new List<Department>
        {
            new() { Name = "Human Resources", Description = "HR Department" },
            new() { Name = "Software Development", Description = "Software Development Department" },
            new() { Name = "Marketing", Description = "Marketing Department" },
            new() { Name = "Sales", Description = "Sales Department" },
            new() { Name = "Finance", Description = "Finance Department" },
        };

        await context.Departments.AddRangeAsync(departments);
        await context.SaveChangesAsync();

        var employees = new List<Employee>();
        for (int i = 1; i <= 50; i++)
        {
            employees.Add(new Employee
            {
                Name = $"Employee {i}",
                Email = $"employee{i}@company.com",
                Phone = $"+20100{i:D5}",
                Salary = 5000 + (i * 200),
                DepartmentId = departments[i % 5].Id,
            });
        }

        await context.Employees.AddRangeAsync(employees);
        await context.SaveChangesAsync();

        var projects = new List<Project>
        {
            new() { Name = "Internal HR Portal", Description = "Employee self-service portal", Deadline = DateTime.UtcNow.AddMonths(3) },
            new() { Name = "E-Commerce Platform", Description = "Online shopping platform", Deadline = DateTime.UtcNow.AddMonths(6) },
            new() { Name = "Mobile Banking App", Description = "Mobile banking application", Deadline = DateTime.UtcNow.AddMonths(4) },
            new() { Name = "CRM System", Description = "Customer relationship management", Deadline = DateTime.UtcNow.AddMonths(5) },
            new() { Name = "Data Analytics Dashboard", Description = "Business intelligence dashboard", Deadline = DateTime.UtcNow.AddMonths(2) },
        };

        await context.Projects.AddRangeAsync(projects);
        await context.SaveChangesAsync();

        var random = new Random(42);
        var employeeProjects = new List<EmployeeProject>();
        for (int i = 0; i < 50; i++)
        {
            var empId = employees[i].Id;
            var projId = projects[i % 5].Id;
            employeeProjects.Add(new EmployeeProject
            {
                EmployeeId = empId,
                ProjectId = projId,
                Role = i % 2 == 0 ? "Developer" : "Tester",
            });
        }

        await context.EmployeeProjects.AddRangeAsync(employeeProjects);
        await context.SaveChangesAsync();
    }
}