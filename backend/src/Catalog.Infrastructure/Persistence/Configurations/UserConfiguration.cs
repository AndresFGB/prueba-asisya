using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Users (ED-03, R06I).</summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.UserId);
        builder.Property(user => user.UserId).UseIdentityByDefaultColumn();

        builder.Property(user => user.UserName)
            .HasMaxLength(User.UserNameMaxLength)
            .IsRequired();

        builder.Property(user => user.PasswordHash)
            .HasColumnType("text")
            .IsRequired();

        builder.HasIndex(user => user.UserName).IsUnique();
    }
}
