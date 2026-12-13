using Catalog.Application.Employees;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class EmployeeRepository(CatalogDbContext context) : IEmployeeRepository
{
    public Task<Employee?> FindByIdAsync(int employeeId, CancellationToken cancellationToken) =>
        context.Employees.AsNoTracking()
            .SingleOrDefaultAsync(employee => employee.EmployeeId == employeeId, cancellationToken);

    public async Task<IReadOnlyList<Employee>> ListAsync(CancellationToken cancellationToken) =>
        await context.Employees.AsNoTracking()
            .Include(employee => employee.Manager)
            .OrderBy(employee => employee.EmployeeId)
            .ToListAsync(cancellationToken);
}
