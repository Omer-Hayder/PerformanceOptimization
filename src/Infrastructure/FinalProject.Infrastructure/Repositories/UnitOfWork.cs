using FinalProject.Core.Entities;
using FinalProject.Core.Interfaces;
using FinalProject.Infrastructure.Data;

namespace FinalProject.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private IGenericRepository<Employee>? _employees;
    private IGenericRepository<Department>? _departments;
    private IGenericRepository<Project>? _projects;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IGenericRepository<Employee> Employees
        => _employees ??= new GenericRepository<Employee>(_context);

    public IGenericRepository<Department> Departments
        => _departments ??= new GenericRepository<Department>(_context);

    public IGenericRepository<Project> Projects
        => _projects ??= new GenericRepository<Project>(_context);

    public async Task<int> CompleteAsync()
        => await _context.SaveChangesAsync();

    public void Dispose()
        => _context.Dispose();
}