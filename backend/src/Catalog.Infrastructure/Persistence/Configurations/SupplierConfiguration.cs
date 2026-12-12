using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Suppliers (ED-07, R11I). Solo CompanyName es obligatorio (S-19).</summary>
public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");

        builder.HasKey(supplier => supplier.SupplierId);
        builder.Property(supplier => supplier.SupplierId).UseIdentityByDefaultColumn();

        builder.Property(supplier => supplier.CompanyName).HasMaxLength(40).IsRequired();
        builder.Property(supplier => supplier.ContactName).HasMaxLength(30);
        builder.Property(supplier => supplier.ContactTitle).HasMaxLength(30);
        builder.Property(supplier => supplier.Address).HasMaxLength(60);
        builder.Property(supplier => supplier.City).HasMaxLength(15);
        builder.Property(supplier => supplier.Region).HasMaxLength(15);
        builder.Property(supplier => supplier.PostalCode).HasMaxLength(10);
        builder.Property(supplier => supplier.Country).HasMaxLength(15);
        builder.Property(supplier => supplier.Phone).HasMaxLength(24);
        builder.Property(supplier => supplier.Fax).HasMaxLength(24);
        builder.Property(supplier => supplier.HomePage).HasColumnType("text");

        // I1 e I2 del modelo.
        builder.HasIndex(supplier => supplier.CompanyName);
        builder.HasIndex(supplier => supplier.PostalCode);
    }
}
