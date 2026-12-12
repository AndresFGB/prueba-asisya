using System.Reflection;
using System.Xml.Linq;

namespace Catalog.UnitTests.Architecture;

/// <summary>
/// Vigila la regla de dependencias de la arquitectura limpia (R13NF) y que las pruebas
/// unitarias no dependan de infraestructura externa (R20NF).
/// </summary>
public class LayerDependencyTests
{
    /// <summary>Tabla de capas de docs/bloques/00_CONTEXTO.md.</summary>
    public static TheoryData<string, string[]> AllowedProjectReferences => new()
    {
        { "Catalog.Domain", [] },
        { "Catalog.Application", ["Catalog.Domain"] },
        { "Catalog.Infrastructure", ["Catalog.Application", "Catalog.Domain"] },
        { "Catalog.Api", ["Catalog.Application", "Catalog.Infrastructure"] },
        { "Catalog.UnitTests", ["Catalog.Application", "Catalog.Domain"] },
        { "Catalog.IntegrationTests", ["Catalog.Api"] },
    };

    [Theory]
    [MemberData(nameof(AllowedProjectReferences))]
    public void Project_references_match_the_layer_table(string project, string[] allowed)
    {
        var actual = ReadProjectReferences(project);

        var forbidden = actual.Except(allowed).ToArray();
        var missing = allowed.Except(actual).ToArray();

        Assert.True(
            forbidden.Length == 0,
            $"{project} referencia proyectos no permitidos: {string.Join(", ", forbidden)}.");
        Assert.True(
            missing.Length == 0,
            $"{project} no referencia proyectos esperados: {string.Join(", ", missing)}.");
    }

    [Fact]
    public void Domain_assembly_references_no_other_layer_nor_persistence()
    {
        var references = ReferencedAssemblyNames("Catalog.Domain");

        var forbidden = references
            .Where(name => name.StartsWith("Catalog.", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || name.StartsWith("Npgsql", StringComparison.Ordinal))
            .ToArray();

        Assert.True(
            forbidden.Length == 0,
            $"Catalog.Domain depende de: {string.Join(", ", forbidden)}.");
    }

    [Fact]
    public void Application_assembly_references_only_domain_and_no_persistence()
    {
        var references = ReferencedAssemblyNames("Catalog.Application");

        var forbidden = references
            .Where(name => (name.StartsWith("Catalog.", StringComparison.Ordinal) && name != "Catalog.Domain")
                || name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || name.StartsWith("Npgsql", StringComparison.Ordinal))
            .ToArray();

        Assert.True(
            forbidden.Length == 0,
            $"Catalog.Application depende de: {string.Join(", ", forbidden)}.");
    }

    /// <summary>
    /// Paquetes NuGet permitidos en las capas internas. Complementa la prueba por reflexión, que
    /// solo ve los ensamblados que el código usa: un paquete referenciado sin usar no aparece ahí.
    /// </summary>
    public static TheoryData<string, string[]> AllowedInnerLayerPackages => new()
    {
        { "Catalog.Domain", [] },
        { "Catalog.Application", ["Microsoft.Extensions.Options"] },
    };

    [Theory]
    [MemberData(nameof(AllowedInnerLayerPackages))]
    public void Inner_layer_package_references_are_allowed_and_free_of_persistence(string project, string[] allowed)
    {
        var packages = ReadPackageReferences(project);

        var persistence = packages
            .Where(name => name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || name.StartsWith("Npgsql", StringComparison.Ordinal))
            .ToArray();
        var notAllowed = packages.Except(allowed).ToArray();

        Assert.True(
            persistence.Length == 0,
            $"{project} no debe depender de la persistencia: {string.Join(", ", persistence)}.");
        Assert.True(
            notAllowed.Length == 0,
            $"{project} referencia paquetes no permitidos: {string.Join(", ", notAllowed)}.");
    }

    [Fact]
    public void Unit_tests_do_not_reference_containers_nor_database_drivers()
    {
        var packages = ReadPackageReferences("Catalog.UnitTests");

        var forbidden = packages
            .Where(name => name.StartsWith("Testcontainers", StringComparison.Ordinal)
                || name.StartsWith("Npgsql", StringComparison.Ordinal))
            .ToArray();

        Assert.True(
            forbidden.Length == 0,
            $"Catalog.UnitTests no debe depender de Docker ni de la base de datos: {string.Join(", ", forbidden)}.");
    }

    private static string[] ReadPackageReferences(string project) =>
        XDocument.Load(SolutionPaths.ProjectFile(project))
            .Descendants("PackageReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .ToArray();

    private static string[] ReadProjectReferences(string project) =>
        XDocument.Load(SolutionPaths.ProjectFile(project))
            .Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
            .ToArray();

    private static string[] ReferencedAssemblyNames(string assemblyName) =>
        Assembly.Load(assemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();
}
