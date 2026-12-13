using System.Net.Sockets;
using Npgsql;

namespace Catalog.Infrastructure.Persistence;

/// <summary>Distingue «la base no está disponible» de un error de datos o de programación (R32NF).</summary>
public static class DatabaseFailures
{
    public static bool IsUnavailable(Exception? exception)
    {
        // EF Core envuelve el fallo de Npgsql: se recorre la cadena de causas.
        for (; exception is not null; exception = exception.InnerException)
        {
            var unavailable = exception switch
            {
                // Conexión rechazada o perdida (08), servidor apagándose o arrancando (57P), sin conexiones libres.
                PostgresException postgres =>
                    postgres.SqlState.StartsWith("08", StringComparison.Ordinal)
                    || postgres.SqlState.StartsWith("57P", StringComparison.Ordinal)
                    || postgres.SqlState == PostgresErrorCodes.TooManyConnections,
                NpgsqlException npgsql => npgsql.IsTransient,
                // El nombre del servidor deja de resolverse cuando su contenedor se detiene.
                SocketException => true,
                _ => false,
            };

            if (unavailable)
            {
                return true;
            }
        }

        return false;
    }
}
