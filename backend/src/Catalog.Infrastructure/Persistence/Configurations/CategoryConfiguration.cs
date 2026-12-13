using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Categories (ED-02, R02I).</summary>
public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(category => category.CategoryId);
        builder.Property(category => category.CategoryId).UseIdentityByDefaultColumn();

        builder.Property(category => category.CategoryName)
            .HasMaxLength(15)
            .IsRequired();

        builder.Property(category => category.Description)
            .HasColumnType("text");

        builder.Property(category => category.Picture)
            .HasMaxLength(500);

        // R39F. xmin es de PostgreSQL: no se crea ni se escribe.
        builder.Property(category => category.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        // U1 del modelo.
        builder.HasIndex(category => category.CategoryName).IsUnique();
    }
}
