using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla AuditLogs (ED-04, R07I).</summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(log => log.AuditId);
        builder.Property(log => log.AuditId).UseIdentityByDefaultColumn();

        builder.Property(log => log.UserName).HasMaxLength(User.UserNameMaxLength).IsRequired();
        builder.Property(log => log.Action).HasMaxLength(AuditLog.ActionMaxLength).IsRequired();
        builder.Property(log => log.EntityType).HasMaxLength(AuditLog.EntityMaxLength).IsRequired();
        builder.Property(log => log.EntityId).HasMaxLength(AuditLog.EntityIdMaxLength).IsRequired();
        builder.Property(log => log.IpAddress).HasMaxLength(AuditLog.IpMaxLength).IsRequired();
        builder.Property(log => log.UserAgent).HasMaxLength(AuditLog.UserAgentMaxLength).IsRequired();
        builder.Property(log => log.CorrelationId).HasMaxLength(AuditLog.CorrelationMaxLength).IsRequired();
        builder.Property(log => log.Instance).HasMaxLength(AuditLog.InstanceMaxLength).IsRequired();
        builder.Property(log => log.OldValues).HasColumnType("jsonb");
        builder.Property(log => log.NewValues).HasColumnType("jsonb");
        builder.Property(log => log.Reason).HasMaxLength(AuditLog.ReasonMaxLength);
        builder.Property(log => log.Result).HasMaxLength(AuditLog.ResultMaxLength).IsRequired();

        builder.HasIndex(log => log.OccurredAt);
    }
}
