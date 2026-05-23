namespace FinalProject.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IGenericRepository<Entities.Employee> Employees { get; }
    IGenericRepository<Entities.Department> Departments { get; }
    IGenericRepository<Entities.Project> Projects { get; }
    Task<int> CompleteAsync();
}
