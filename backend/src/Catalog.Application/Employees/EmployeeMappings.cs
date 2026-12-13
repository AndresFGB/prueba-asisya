using Catalog.Domain.Entities;

namespace Catalog.Application.Employees;

public static class EmployeeMappings
{
    public static EmployeeResponse ToResponse(this Employee employee) =>
        new()
        {
            EmployeeId = employee.EmployeeId,
            LastName = employee.LastName,
            FirstName = employee.FirstName,
            Title = employee.Title,
            TitleOfCourtesy = employee.TitleOfCourtesy,
            Extension = employee.Extension,
            ReportsTo = employee.ReportsTo,
            ReportsToName = employee.Manager is { } manager ? $"{manager.FirstName} {manager.LastName}" : null,
        };
}
