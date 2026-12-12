namespace Catalog.Domain.Entities;

/// <summary>
/// Agrupación de productos (ED-02, R02I). Tabla Categories del modelo.
/// </summary>
public class Category
{
    public int CategoryId { get; set; }

    /// <summary>Nombre único; obligatorio, hasta 15 caracteres (U1).</summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>Descripción opcional, sin límite de longitud.</summary>
    public string? Description { get; set; }

    /// <summary>URL de la imagen de la categoría; opcional, hasta 500 caracteres (S-04).</summary>
    public string? Picture { get; set; }

    public ICollection<Product> Products { get; set; } = [];
}
