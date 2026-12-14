using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Api.Database;

/// <summary>
/// Unos pocos clientes y proveedores ficticios para que las pantallas no arranquen vacías. Cada tabla se
/// llena solo si no tiene filas.
/// </summary>
public static class SampleData
{
    public static async Task SeedAsync(CatalogDbContext context, CancellationToken cancellationToken)
    {
        if (!await context.Customers.AnyAsync(cancellationToken))
        {
            context.Customers.AddRange(
                new Customer { CompanyName = "Datos del Valle", ContactName = "Laura Gil", City = "Cali", Country = "Colombia" },
                new Customer { CompanyName = "Logística Andina", ContactName = "Pedro Ruiz", City = "Bogotá", Country = "Colombia" },
                new Customer { CompanyName = "Clínica del Norte", ContactName = "Sofía Mora", City = "Barranquilla", Country = "Colombia" });
        }

        if (!await context.Suppliers.AnyAsync(cancellationToken))
        {
            context.Suppliers.AddRange(
                new Supplier { CompanyName = "Equipos Cumbre", City = "Medellín", Country = "Colombia" },
                new Supplier { CompanyName = "Nube Austral", City = "Santiago", Country = "Chile" });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
