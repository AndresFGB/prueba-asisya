using System.Reflection;
using Catalog.Application.Products;

namespace Catalog.UnitTests.Architecture;

/// <summary>Cada servicio de Aplicación tiene su clase de pruebas unitarias (R12NF).</summary>
public class ApplicationServiceCoverageTests
{
    private static readonly string[] ServiceSuffixes = ["Service", "Seeder", "Processor", "Generator"];

    public static TheoryData<string> Services => new(
        typeof(ProductService).Assembly.GetExportedTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false }
                && ServiceSuffixes.Any(suffix => type.Name.EndsWith(suffix, StringComparison.Ordinal)))
            .Select(type => type.Name)
            .Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Services))]
    public void Service_has_its_own_unit_tests(string service)
    {
        var tests = typeof(ApplicationServiceCoverageTests).Assembly.GetTypes()
            .Where(type => type.Name == $"{service}Tests")
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null);

        Assert.True(tests.Any(), $"{service} no tiene la clase {service}Tests con al menos un caso.");
    }
}
