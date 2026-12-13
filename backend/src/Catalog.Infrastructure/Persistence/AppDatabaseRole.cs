using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// El usuario de base de datos de la API: lee y escribe, pero en la auditoría solo inserta y
/// consulta (R28NF, diseño D5). Lo aplica el dueño del esquema después de migrar.
/// </summary>
public static class AppDatabaseRole
{
    public static async Task EnsureAsync(
        CatalogDbContext context,
        string userName,
        string password,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        await context.Database.OpenConnectionAsync(cancellationToken);
        var connection = (NpgsqlConnection)context.Database.GetDbConnection();

        if (string.Equals(userName, await ScalarAsync(connection, "SELECT current_user::text", cancellationToken)))
        {
            throw new InvalidOperationException(
                "El usuario de la API debe ser distinto del dueño del esquema: el dueño puede alterar la auditoría.");
        }

        var role = new NpgsqlCommandBuilder().QuoteIdentifier(userName);
        var exists = await ScalarAsync(
            connection,
            "SELECT 'x' FROM pg_roles WHERE rolname = @user",
            cancellationToken,
            ("user", userName));

        // CREATE ROLE no admite parámetros: PostgreSQL escapa el nombre y la contraseña con format().
        var statement = await ScalarAsync(
            connection,
            exists is null
                ? "SELECT format('CREATE ROLE %I LOGIN PASSWORD %L', @user, @password)"
                : "SELECT format('ALTER ROLE %I LOGIN PASSWORD %L', @user, @password)",
            cancellationToken,
            ("user", userName),
            ("password", password));

        await ExecuteAsync(connection, statement!, cancellationToken);
        await ExecuteAsync(
            connection,
            $"""
            GRANT USAGE ON SCHEMA public TO {role};
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO {role};
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO {role};
            REVOKE UPDATE, DELETE, TRUNCATE ON "AuditLogs" FROM {role};
            REVOKE INSERT, UPDATE, DELETE ON "__EFMigrationsHistory" FROM {role};
            """,
            cancellationToken);
    }

    private static async Task<string?> ScalarAsync(
        NpgsqlConnection connection,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, string Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (string?)await command.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(
        NpgsqlConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
