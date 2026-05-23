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
public class ProjectsController : ControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly ILogger<ProjectsController> _logger;

    public ProjectsController(IUnitOfWork uow, ICacheService cache, ILogger<ProjectsController> logger)
    {
        _uow = uow;
        _cache = cache;
        _logger = logger;
    }

    [HttpGet]
    [ResponseCache(Duration = 120, VaryByQueryKeys = ["page", "pageSize"])]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var cacheKey = $"projects_page_{page}_{pageSize}";

        var cached = await _cache.GetAsync<IReadOnlyList<ProjectResponse>>(cacheKey);
        if (cached is not null)
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return Ok(cached);
        }

        _logger.LogInformation("Fetching projects page {Page} (size {PageSize}) from database", page, pageSize);

        var projects = await _uow.Projects.GetPagedAsync(page, pageSize);
        var totalCount = await _uow.Projects.CountAsync();

        var result = projects.Select(p => new ProjectResponse(
            p.Id, p.Name, p.Description, p.Deadline,
            p.EmployeeProjects?.Count ?? 0,
            p.CreatedAt
        )).ToList();

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5));

        Response.Headers["X-Total-Count"] = totalCount.ToString();
        Response.Headers["X-Page"] = page.ToString();
        Response.Headers["X-Page-Size"] = pageSize.ToString();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectDetailsResponse>> GetById(int id)
    {
        var cacheKey = $"project_{id}";

        var cached = await _cache.GetAsync<ProjectDetailsResponse>(cacheKey);
        if (cached is not null)
            return Ok(cached);

        var project = await _uow.Projects.FindSingleAsync(p => p.Id == id);
        if (project is null)
            return NotFound(new { message = $"Project with ID {id} not found" });

        var members = project.EmployeeProjects?
            .Select(ep => new EmployeeBrief(
                ep.EmployeeId, ep.Employee?.Name ?? "", ep.Role))
            .ToList() ?? [];

        var result = new ProjectDetailsResponse(
            project.Id, project.Name, project.Description, project.Deadline,
            members, project.CreatedAt);

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5));

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create([FromBody] CreateProjectRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Name is required" });

        var project = new Project
        {
            Name = request.Name,
            Description = request.Description,
            Deadline = request.Deadline,
        };

        await _uow.Projects.AddAsync(project);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync("projects_page_1_10");

        _logger.LogInformation("Created project {Name} with ID {Id}", project.Name, project.Id);

        return CreatedAtAction(nameof(GetById), new { id = project.Id }, new ProjectResponse(
            project.Id, project.Name, project.Description, project.Deadline, 0, project.CreatedAt));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProjectResponse>> Update(int id, [FromBody] UpdateProjectRequest request)
    {
        var project = await _uow.Projects.GetByIdAsync(id);
        if (project is null)
            return NotFound(new { message = $"Project with ID {id} not found" });

        project.Name = request.Name;
        project.Description = request.Description;
        project.Deadline = request.Deadline;

        _uow.Projects.Update(project);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync("projects_page_1_10");
        await _cache.RemoveAsync($"project_{id}");

        _logger.LogInformation("Updated project ID {Id}", id);

        return Ok(new ProjectResponse(
            project.Id, project.Name, project.Description, project.Deadline,
            project.EmployeeProjects?.Count ?? 0, project.CreatedAt));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var project = await _uow.Projects.GetByIdAsync(id);
        if (project is null)
            return NotFound(new { message = $"Project with ID {id} not found" });

        _uow.Projects.Delete(project);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync("projects_page_1_10");
        await _cache.RemoveAsync($"project_{id}");

        _logger.LogInformation("Deleted project ID {Id}", id);

        return NoContent();
    }

    [HttpPost("{projectId:int}/assign/{employeeId:int}")]
    public async Task<ActionResult> AssignEmployee(int projectId, int employeeId, [FromBody] AssignRoleRequest? request)
    {
        var project = await _uow.Projects.GetByIdAsync(projectId);
        if (project is null)
            return NotFound(new { message = $"Project with ID {projectId} not found" });

        var employee = await _uow.Employees.GetByIdAsync(employeeId);
        if (employee is null)
            return NotFound(new { message = $"Employee with ID {employeeId} not found" });

        var alreadyAssigned = project.EmployeeProjects?
            .Any(ep => ep.EmployeeId == employeeId) ?? false;

        if (alreadyAssigned)
            return Conflict(new { message = "Employee is already assigned to this project" });

        project.EmployeeProjects ??= new List<EmployeeProject>();
        project.EmployeeProjects.Add(new EmployeeProject
        {
            EmployeeId = employeeId,
            ProjectId = projectId,
            Role = request?.Role ?? "Member",
        });

        await _uow.CompleteAsync();
        await _cache.RemoveAsync($"project_{projectId}");

        _logger.LogInformation("Assigned employee {EmpId} to project {ProjId}", employeeId, projectId);

        return Ok(new { message = "Employee assigned successfully" });
    }

    [HttpDelete("{projectId:int}/unassign/{employeeId:int}")]
    public async Task<ActionResult> UnassignEmployee(int projectId, int employeeId)
    {
        var project = await _uow.Projects.FindSingleAsync(p => p.Id == projectId);
        if (project is null)
            return NotFound(new { message = $"Project with ID {projectId} not found" });

        var assignment = project.EmployeeProjects?
            .FirstOrDefault(ep => ep.EmployeeId == employeeId);

        if (assignment is null)
            return NotFound(new { message = "Employee is not assigned to this project" });

        _uow.Projects.Update(project);
        await _uow.CompleteAsync();

        await _cache.RemoveAsync($"project_{projectId}");

        _logger.LogInformation("Unassigned employee {EmpId} from project {ProjId}", employeeId, projectId);

        return NoContent();
    }
}