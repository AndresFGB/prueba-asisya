namespace Catalog.Application.BulkLoads;

/// <summary>Categorías que deben existir para generar productos (R06F, R05I).</summary>
public sealed record BulkLoadCategories(int ServersId, int CloudId)
{
    public const string ServersName = "SERVIDORES";
    public const string CloudName = "CLOUD";
}
