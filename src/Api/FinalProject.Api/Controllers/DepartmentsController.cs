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
public class DepartmentsController : ControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly ILogger<DepartmentsController> _logger;

    public DepartmentsController(IUnitOfWork uow, ICacheService cache, ILogger<DepartmentsController> logger)
    {
        _uow = uow;
        _cache = cache;
        _logger = logger;
    }

    [HttpGet]
    [ResponseCache(Duration = 120, VaryByQueryKeys = ["includeEmployees"])]
    public async Task<ActionResult<IReadOnlyList<DepartmentResponse>>> GetAll(
        [FromQuery] bool includeEmployees = false)
    {
        var cacheKey = $"departments_all_{includeEmployees}";

        var cached = await _cache.GetAsync<IReadOnlyList<DepartmentResponse>>(cacheKey);
        if (cached is not null)
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return Ok(cached);
        }

        _logger.LogInformation("Fetching departments from database");
        var departments = await _uow.Departments.GetAllAsync();

        var result = departments.Select(d => new DepartmentResponse(
            d.Id, d.Name, d.Description,
            d.Employees?.Count ?? 0,
            d.CreatedAt
        )).ToList();

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ResponseCache(Duration = 60, VaryByQueryKeys = ["id"])]
    public async Task<ActionResult<DepartmentResponse>> GetById(int id)
    {
        var cacheKey = $"department_{id}";

        var cached = await _cache.GetAsync<DepartmentResponse>(cacheKey);
        if (cached is not null)
            return Ok(cached);

        var department = await _uow.Departments.GetByIdAsync(id);
        if (department is null)
            return NotFound(new { message = $"Department with ID {id} not found" });

        var result = new DepartmentResponse(
            department.Id, department.Name, department.Description,
            department.Employees?.Count ?? 0,
            department.CreatedAt);

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<DepartmentResponse>> Create([FromBody] CreateDepartmentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Name is required" });

        var duplicate = await _uow.Departments.FindSingleAsync(d => d.Name == request.Name);
        if (duplicate is not null)
            return Conflict(new { message = "A department with this name already exists" });

        var department = new Department
        {
            Name = request.Name,
            Description = request.Description,
        };

        await _uow.Departments.AddAsync(department);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync("departments_all_True");
        await _cache.RemoveAsync("departments_all_False");

        _logger.LogInformation("Created department {Name} with ID {Id}", department.Name, department.Id);

        return CreatedAtAction(nameof(GetById), new { id = department.Id }, new DepartmentResponse(
            department.Id, department.Name, department.Description, 0, department.CreatedAt));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DepartmentResponse>> Update(int id, [FromBody] UpdateDepartmentRequest request)
    {
        var department = await _uow.Departments.GetByIdAsync(id);
        if (department is null)
            return NotFound(new { message = $"Department with ID {id} not found" });

        var duplicate = await _uow.Departments.FindSingleAsync(d => d.Name == request.Name && d.Id != id);
        if (duplicate is not null)
            return Conflict(new { message = "Another department already uses this name" });

        department.Name = request.Name;
        department.Description = request.Description;

        _uow.Departments.Update(department);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync("departments_all_True");
        await _cache.RemoveAsync("departments_all_False");
        await _cache.RemoveAsync($"department_{id}");

        _logger.LogInformation("Updated department ID {Id}", id);

        return Ok(new DepartmentResponse(
            department.Id, department.Name, department.Description,
            department.Employees?.Count ?? 0,
            department.CreatedAt));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var department = await _uow.Departments.GetByIdAsync(id);
        if (department is null)
            return NotFound(new { message = $"Department with ID {id} not found" });

        if (department.Employees?.Count > 0)
            return BadRequest(new { message = "Cannot delete department with assigned employees" });

        _uow.Departments.Delete(department);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync("departments_all_True");
        await _cache.RemoveAsync("departments_all_False");
        await _cache.RemoveAsync($"department_{id}");

        _logger.LogInformation("Deleted department ID {Id}", id);

        return NoContent();
    }
}