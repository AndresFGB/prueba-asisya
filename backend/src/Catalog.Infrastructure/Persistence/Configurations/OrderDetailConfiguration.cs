using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla OrderDetails (ED-12, R16I), con llave compuesta.</summary>
public class OrderDetailConfiguration : IEntityTypeConfiguration<OrderDetail>
{
    public void Configure(EntityTypeBuilder<OrderDetail> builder)
    {
        builder.ToTable("OrderDetails", table =>
        {
            table.HasCheckConstraint("CK_OrderDetails_UnitPrice", "\"UnitPrice\" >= 0");
            table.HasCheckConstraint("CK_OrderDetails_Quantity", "\"Quantity\" > 0");
            table.HasCheckConstraint("CK_OrderDetails_Discount", "\"Discount\" >= 0 AND \"Discount\" <= 1");
        });

        builder.HasKey(detail => new { detail.OrderId, detail.ProductId });

        builder.Property(detail => detail.UnitPrice).HasPrecision(10, 2);
        builder.Property(detail => detail.Discount).HasPrecision(3, 2).HasDefaultValue(0m);

        builder.HasOne<Order>()
            .WithMany(order => order.Details)
            .HasForeignKey(detail => detail.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        // R72F: la base impide borrar un producto con ventas.
        builder.HasOne(detail => detail.Product)
            .WithMany()
            .HasForeignKey(detail => detail.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
