namespace Catalog.IntegrationTests.Configuration;

/// <summary>
/// Pruebas que cambian variables de entorno del proceso: no corren en paralelo con otras.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentCollection
{
    public const string Name = "Environment";
}
