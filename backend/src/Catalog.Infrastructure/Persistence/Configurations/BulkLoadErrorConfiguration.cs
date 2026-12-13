using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla BulkLoadErrors (ED-06, R10I).</summary>
public class BulkLoadErrorConfiguration : IEntityTypeConfiguration<BulkLoadError>
{
    public void Configure(EntityTypeBuilder<BulkLoadError> builder)
    {
        builder.ToTable("BulkLoadErrors");

        builder.HasKey(error => error.ErrorId);
        builder.Property(error => error.ErrorId).UseIdentityByDefaultColumn();

        builder.Property(error => error.Field).HasMaxLength(BulkLoadError.FieldMaxLength);
        builder.Property(error => error.Code).HasMaxLength(BulkLoadError.CodeMaxLength).IsRequired();
        builder.Property(error => error.Message).HasMaxLength(BulkLoadError.MessageMaxLength).IsRequired();

        builder.HasOne<BulkLoad>()
            .WithMany()
            .HasForeignKey(error => error.BulkLoadId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(error => new { error.BulkLoadId, error.Position });
    }
}
