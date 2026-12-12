namespace Catalog.IntegrationTests.Infrastructure;

/// <summary>Comparte un único contenedor de PostgreSQL entre las clases de prueba de la colección.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
