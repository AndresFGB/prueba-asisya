using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>
/// Tabla Products (ED-01, R01I, R03I, R17I). Solo ProductName es obligatorio (S-19); los
/// numéricos y Discontinued son opcionales, con 0 o falso por defecto, y los CHECK aceptan NULL.
/// </summary>
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", table =>
        {
            table.HasCheckConstraint("CK_Products_UnitPrice", "\"UnitPrice\" >= 0");
            table.HasCheckConstraint("CK_Products_UnitsInStock", "\"UnitsInStock\" >= 0");
            table.HasCheckConstraint("CK_Products_UnitsOnOrder", "\"UnitsOnOrder\" >= 0");
            table.HasCheckConstraint("CK_Products_ReorderLevel", "\"ReorderLevel\" >= 0");
        });

        builder.HasKey(product => product.ProductId);
        builder.Property(product => product.ProductId).UseIdentityByDefaultColumn();

        builder.Property(product => product.ProductName).HasMaxLength(40).IsRequired();
        builder.Property(product => product.QuantityPerUnit).HasMaxLength(20);

        builder.Property(product => product.UnitPrice)
            .HasPrecision(10, 2)
            .HasDefaultValue(0m);
        builder.Property(product => product.UnitsInStock).HasDefaultValue((short)0);
        builder.Property(product => product.UnitsOnOrder).HasDefaultValue((short)0);
        builder.Property(product => product.ReorderLevel).HasDefaultValue((short)0);
        builder.Property(product => product.Discontinued).HasDefaultValue(false);

        // R08I (ED-01). xmin es de PostgreSQL: no se crea ni se escribe.
        builder.Property(product => product.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken(); // R39F: el UPDATE compara la versión leída.
        builder.HasIndex(product => new { product.BulkLoadId, product.LoadPosition }).IsUnique();

        // Llaves foráneas opcionales; la base nunca deja referencias rotas (diseño D6).
        builder.HasOne(product => product.Category)
            .WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(product => product.Supplier)
            .WithMany(supplier => supplier.Products)
            .HasForeignKey(product => product.SupplierId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(product => product.BulkLoad)
            .WithMany()
            .HasForeignKey(product => product.BulkLoadId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // S-16: I3, I1/I2 (uno solo), I4/I5 (uno solo) y UnitPrice para filtrar y ordenar.
        // Los índices de CategoryId y SupplierId los crea EF Core por convención para las FK.
        builder.HasIndex(product => product.ProductName);
        builder.HasIndex(product => product.UnitPrice);

        // R10F, R39NF (AD-03): índice de trigramas para la búsqueda parcial con ILIKE.
        // Es de otro tipo, así que no cuenta como índice repetido de ProductName (S-16).
        builder.HasIndex(product => product.ProductName, "IX_Products_ProductName_Trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");
    }
}
