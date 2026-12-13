namespace Catalog.Domain.Entities;

/// <summary>
/// Artículo del catálogo (ED-01, R01I). Tabla Products del modelo.
/// </summary>
/// <remarks>
/// Solo <see cref="ProductName"/> es obligatorio en la base de datos (S-19). Los campos
/// numéricos y <see cref="Discontinued"/> son opcionales y no se inicializan aquí: si se
/// dejan en <c>null</c>, la base de datos aplica su valor por defecto (0 o falso).
/// </remarks>
public class Product
{
    public int ProductId { get; set; }

    /// <summary>Nombre; obligatorio, hasta 40 caracteres (I3).</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Opcional en la base de datos, obligatoria en la API (S-15).</summary>
    public int? CategoryId { get; set; }

    public Category? Category { get; set; }

    /// <summary>Opcional; en la entrega 1 queda vacío (S-03).</summary>
    public int? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public string? QuantityPerUnit { get; set; }

    /// <summary>Precio con dos decimales; mayor o igual a 0 cuando tiene valor.</summary>
    public decimal? UnitPrice { get; set; }

    public short? UnitsInStock { get; set; }

    public short? UnitsOnOrder { get; set; }

    public short? ReorderLevel { get; set; }

    public bool? Discontinued { get; set; }

    /// <summary>Carga masiva que lo creó; vacío si se creó individualmente (ED-01, R23NF).</summary>
    public int? BulkLoadId { get; set; }

    public BulkLoad? BulkLoad { get; set; }

    /// <summary>Posición dentro de su carga, desde 1; única junto con <see cref="BulkLoadId"/> (R08I).</summary>
    public int? LoadPosition { get; set; }

    /// <summary>Quién lo creó; vacío en filas anteriores a la auditoría.</summary>
    public int? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    /// <summary>La columna de sistema <c>xmin</c>: cambia con cada escritura de la fila.</summary>
    public uint Version { get; set; }
}
