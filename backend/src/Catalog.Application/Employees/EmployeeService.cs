namespace Catalog.Application.Employees;

/// <summary>Consulta de empleados (R62F).</summary>
public sealed class EmployeeService(IEmployeeRepository employees)
{
    public async Task<IReadOnlyList<EmployeeResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var found = await employees.ListAsync(cancellationToken);

        return [.. found.Select(employee => employee.ToResponse())];
    }
}
