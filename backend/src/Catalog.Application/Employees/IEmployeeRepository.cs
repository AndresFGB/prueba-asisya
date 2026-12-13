using Catalog.Domain.Entities;

namespace Catalog.Application.Employees;

public interface IEmployeeRepository
{
    /// <summary>Todos, por identificador con su jefe cargado: son datos sembrados y pocos (S-20).</summary>
    Task<IReadOnlyList<Employee>> ListAsync(CancellationToken cancellationToken);
}
