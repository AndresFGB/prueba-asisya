namespace Catalog.Application.Audit;

/// <summary>Quién hace la petición y desde dónde (R22F).</summary>
public interface IAuditContext
{
    int? UserId { get; }

    string UserName { get; }

    string IpAddress { get; }

    string UserAgent { get; }

    /// <summary>El mismo identificador de los registros de la aplicación.</summary>
    string CorrelationId { get; }

    /// <summary>Réplica que atiende la petición.</summary>
    string Instance { get; }
}
