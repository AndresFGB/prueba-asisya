namespace Catalog.Application.Audit;

/// <summary>Acciones de ED-04.</summary>
public static class AuditActions
{
    public const string Create = "Crear";
    public const string Update = "Actualizar";
    public const string Delete = "Eliminar";
    public const string Generate = "Generar";
    public const string Import = "Importar";
    public const string Cancel = "Cancelar";
    public const string Retry = "Reintentar";
    public const string Undo = "Deshacer";
    public const string Resume = "Reanudar";
    public const string Login = "IniciarSesión";

    public static readonly string[] All =
        [Create, Update, Delete, Generate, Import, Cancel, Retry, Undo, Resume, Login];
}

/// <summary>Tipos de entidad de ED-04.</summary>
public static class AuditEntities
{
    public const string Product = "Producto";
    public const string Category = "Categoría";
    public const string BulkLoad = "Carga";
    public const string Session = "Sesión";

    public static readonly string[] All = [Product, Category, BulkLoad, Session];
}
