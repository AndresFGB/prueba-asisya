using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Orders (ED-11, R15I).</summary>
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", table =>
        {
            table.HasCheckConstraint("CK_Orders_Status", "\"Status\" IN ('Pendiente','Despachada','Cancelada')");
            table.HasCheckConstraint("CK_Orders_Freight", "\"Freight\" >= 0");
        });

        builder.HasKey(order => order.OrderId);
        builder.Property(order => order.OrderId).UseIdentityByDefaultColumn();

        builder.Property(order => order.Freight).HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(order => order.ShipName).HasMaxLength(40);
        builder.Property(order => order.ShipAddress).HasMaxLength(60);
        builder.Property(order => order.ShipCity).HasMaxLength(15);
        builder.Property(order => order.ShipRegion).HasMaxLength(15);
        builder.Property(order => order.ShipPostalCode).HasMaxLength(10);
        builder.Property(order => order.ShipCountry).HasMaxLength(15);
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(order => order.Customer)
            .WithMany()
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(order => order.Employee)
            .WithMany()
            .HasForeignKey(order => order.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(order => order.Shipper)
            .WithMany()
            .HasForeignKey(order => order.ShipVia)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices del modelo (S-16); los de las llaves foráneas los crea EF Core.
        builder.HasIndex(order => order.OrderDate);
        builder.HasIndex(order => order.ShippedDate);
        builder.HasIndex(order => order.ShipPostalCode);
    }
}
