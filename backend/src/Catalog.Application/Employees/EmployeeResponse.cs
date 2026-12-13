namespace Catalog.Application.Employees;

/// <summary>Empleado con su cargo y su jefe (R62F). Sin datos personales que la consulta no pide.</summary>
public sealed class EmployeeResponse
{
    public int EmployeeId { get; init; }

    public string LastName { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string? Title { get; init; }

    public string? TitleOfCourtesy { get; init; }

    public string? Extension { get; init; }

    public int? ReportsTo { get; init; }

    public string? ReportsToName { get; init; }
}
