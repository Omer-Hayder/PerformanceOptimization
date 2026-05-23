using FinalProject.Api.DTOs;
using FinalProject.Core.Entities;
using FinalProject.Core.Interfaces;
using FinalProject.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinalProject.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(IUnitOfWork uow, ICacheService cache, ILogger<EmployeesController> logger)
    {
        _uow = uow;
        _cache = cache;
        _logger = logger;
    }

    [HttpGet]
    [ResponseCache(Duration = 60, VaryByQueryKeys = ["page", "pageSize"])]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponse>>> GetAll(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var cacheKey = $"employees_page_{page}_{pageSize}";

        var cached = await _cache.GetAsync<IReadOnlyList<EmployeeResponse>>(cacheKey);
        if (cached is not null)
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return Ok(cached);
        }

        _logger.LogInformation("Fetching employees page {Page} (size {PageSize}) from database", page, pageSize);

        var employees = await _uow.Employees.GetPagedAsync(page, pageSize);
        var totalCount = await _uow.Employees.CountAsync();

        var result = employees.Select(e => new EmployeeResponse(
            e.Id, e.Name, e.Email, e.Phone, e.Salary,
            e.Department?.Name ?? "N/A", e.CreatedAt
        )).ToList();

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5));

        Response.Headers["X-Total-Count"] = totalCount.ToString();
        Response.Headers["X-Page"] = page.ToString();
        Response.Headers["X-Page-Size"] = pageSize.ToString();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ResponseCache(Duration = 30, VaryByQueryKeys = ["id"])]
    public async Task<ActionResult<EmployeeDetailsResponse>> GetById(int id)
    {
        var cacheKey = $"employee_{id}";

        var cached = await _cache.GetAsync<EmployeeDetailsResponse>(cacheKey);
        if (cached is not null)
            return Ok(cached);

        var employee = await _uow.Employees.FindSingleAsync(e => e.Id == id);
        if (employee is null)
            return NotFound(new { message = $"Employee with ID {id} not found" });

        var projects = employee.EmployeeProjects?
            .Select(ep => new ProjectBrief(ep.ProjectId, ep.Project?.Name ?? "", ep.Role))
            .ToList() ?? [];

        var result = new EmployeeDetailsResponse(
            employee.Id, employee.Name, employee.Email, employee.Phone,
            employee.Salary, employee.Department?.Name ?? "N/A",
            employee.CreatedAt, projects);

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5));

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeResponse>> Create([FromBody] CreateEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Name is required" });

        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required" });

        var department = await _uow.Departments.GetByIdAsync(request.DepartmentId);
        if (department is null)
            return BadRequest(new { message = $"Department with ID {request.DepartmentId} not found" });

        var existing = await _uow.Employees.FindSingleAsync(e => e.Email == request.Email);
        if (existing is not null)
            return Conflict(new { message = "An employee with this email already exists" });

        var employee = new Employee
        {
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            Salary = request.Salary,
            DepartmentId = request.DepartmentId,
        };

        await _uow.Employees.AddAsync(employee);
        await _uow.CompleteAsync();

        await InvalidateEmployeeCache();

        _logger.LogInformation("Created employee {Name} with ID {Id}", employee.Name, employee.Id);

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, new EmployeeResponse(
            employee.Id, employee.Name, employee.Email, employee.Phone,
            employee.Salary, department.Name, employee.CreatedAt));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeResponse>> Update(int id, [FromBody] UpdateEmployeeRequest request)
    {
        var employee = await _uow.Employees.GetByIdAsync(id);
        if (employee is null)
            return NotFound(new { message = $"Employee with ID {id} not found" });

        var department = await _uow.Departments.GetByIdAsync(request.DepartmentId);
        if (department is null)
            return BadRequest(new { message = $"Department with ID {request.DepartmentId} not found" });

        var emailConflict = await _uow.Employees.FindSingleAsync(e => e.Email == request.Email && e.Id != id);
        if (emailConflict is not null)
            return Conflict(new { message = "Another employee already uses this email" });

        employee.Name = request.Name;
        employee.Email = request.Email;
        employee.Phone = request.Phone;
        employee.Salary = request.Salary;
        employee.DepartmentId = request.DepartmentId;

        _uow.Employees.Update(employee);
        await _uow.CompleteAsync();

        await InvalidateEmployeeCache();

        _logger.LogInformation("Updated employee ID {Id}", id);

        return Ok(new EmployeeResponse(
            employee.Id, employee.Name, employee.Email, employee.Phone,
            employee.Salary, department.Name, employee.CreatedAt));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var employee = await _uow.Employees.GetByIdAsync(id);
        if (employee is null)
            return NotFound(new { message = $"Employee with ID {id} not found" });

        _uow.Employees.Delete(employee);
        await _uow.CompleteAsync();

        await InvalidateEmployeeCache();

        _logger.LogInformation("Deleted employee ID {Id}", id);

        return NoContent();
    }

    private async Task InvalidateEmployeeCache()
    {
        await _cache.RemoveAsync("employees_page_1_10");
        _logger.LogDebug("Employee cache invalidated");
    }
}