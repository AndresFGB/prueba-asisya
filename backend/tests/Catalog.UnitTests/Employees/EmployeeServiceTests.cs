using Catalog.Application.Employees;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Employees;

/// <summary>Consulta de empleados con su jefe (R62F).</summary>
public class EmployeeServiceTests
{
    [Fact]
    public async Task List_maps_each_employee_with_the_manager_name()
    {
        var manager = new Employee { EmployeeId = 1, FirstName = "Marta", LastName = "Rojas" };
        var seller = new Employee
        {
            EmployeeId = 2,
            FirstName = "Julián",
            LastName = "Peña",
            ReportsTo = 1,
            Manager = manager,
        };
        var employees = new Mock<IEmployeeRepository>(MockBehavior.Strict);
        employees.Setup(repository => repository.ListAsync(CancellationToken.None))
            .ReturnsAsync([manager, seller]);

        var listed = await new EmployeeService(employees.Object).ListAsync(CancellationToken.None);

        Assert.Equal(
            new (int, int?, string?)[] { (1, null, null), (2, 1, "Marta Rojas") },
            listed.Select(employee => (employee.EmployeeId, employee.ReportsTo, employee.ReportsToName)));
    }
}
