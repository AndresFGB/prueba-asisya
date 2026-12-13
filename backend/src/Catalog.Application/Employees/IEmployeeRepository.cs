using Catalog.Domain.Entities;

namespace Catalog.Application.Employees;

public interface IEmployeeRepository
{
    /// <summary>Solo lectura; null si no existe.</summary>
    Task<Employee?> FindByIdAsync(int employeeId, CancellationToken cancellationToken);

    /// <summary>Todos, por identificador con su jefe cargado: son datos sembrados y pocos (S-20).</summary>
    Task<IReadOnlyList<Employee>> ListAsync(CancellationToken cancellationToken);
}
