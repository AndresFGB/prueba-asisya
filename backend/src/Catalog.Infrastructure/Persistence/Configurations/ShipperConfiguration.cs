using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Shippers (ED-10, R14I). Longitudes del Northwind original (S-19).</summary>
public class ShipperConfiguration : IEntityTypeConfiguration<Shipper>
{
    public void Configure(EntityTypeBuilder<Shipper> builder)
    {
        builder.ToTable("Shippers");

        builder.HasKey(shipper => shipper.ShipperId);
        builder.Property(shipper => shipper.ShipperId).UseIdentityByDefaultColumn();

        builder.Property(shipper => shipper.CompanyName).HasMaxLength(40).IsRequired();
        builder.Property(shipper => shipper.Phone).HasMaxLength(24);
    }
}
