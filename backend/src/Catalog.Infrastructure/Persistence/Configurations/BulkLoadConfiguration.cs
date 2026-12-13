using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla BulkLoads (ED-05, R09I). Solo la cola y el avance de la entrega 1.</summary>
public class BulkLoadConfiguration : IEntityTypeConfiguration<BulkLoad>
{
    public void Configure(EntityTypeBuilder<BulkLoad> builder)
    {
        builder.ToTable("BulkLoads", table =>
        {
            table.HasCheckConstraint(
                "CK_BulkLoads_Status",
                "\"Status\" IN ('Pendiente','EnProceso','Completada','Fallida')");
            table.HasCheckConstraint("CK_BulkLoads_Target", "\"Target\" IN ('Productos','Ordenes')");
            table.HasCheckConstraint("CK_BulkLoads_Requested", "\"Requested\" > 0");
            table.HasCheckConstraint("CK_BulkLoads_BatchSize", "\"BatchSize\" > 0");
        });

        builder.HasKey(load => load.BulkLoadId);
        builder.Property(load => load.BulkLoadId).UseIdentityByDefaultColumn();

        builder.Property(load => load.Source)
            .HasMaxLength(BulkLoad.SourceMaxLength)
            .IsRequired();

        // Las cargas anteriores a la fase 2 eran todas de productos.
        builder.Property(load => load.Target)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(BulkLoadTarget.Productos)
            .HasSentinel((BulkLoadTarget)(-1));

        builder.Property(load => load.Failed).HasDefaultValue(0);

        builder.Property(load => load.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(load => load.ProcessedBy).HasMaxLength(BulkLoad.ProcessedByMaxLength);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(load => load.RequestedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
