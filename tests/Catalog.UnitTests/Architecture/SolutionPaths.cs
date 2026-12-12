namespace Catalog.UnitTests.Architecture;

/// <summary>
/// Localiza la raíz del repositorio subiendo desde la carpeta de salida de las pruebas
/// hasta encontrar la solución Catalog (.sln o .slnx).
/// </summary>
internal static class SolutionPaths
{
    private static readonly string[] SolutionFileNames = ["Catalog.sln", "Catalog.slnx"];

    public static string Root { get; } = FindRoot();

    public static string ProjectFile(string projectName)
    {
        var folder = projectName.EndsWith("Tests", StringComparison.Ordinal) ? "tests" : "src";
        return Path.Combine(Root, folder, projectName, projectName + ".csproj");
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (SolutionFileNames.Any(name => File.Exists(Path.Combine(directory.FullName, name))))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"No se encontró {string.Join(" ni ", SolutionFileNames)} subiendo desde {AppContext.BaseDirectory}.");
    }
}
