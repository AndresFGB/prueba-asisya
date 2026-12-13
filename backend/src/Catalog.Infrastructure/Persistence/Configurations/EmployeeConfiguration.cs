using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Employees (ED-09, R13I), con su jerarquía sobre sí misma.</summary>
public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        builder.HasKey(employee => employee.EmployeeId);
        builder.Property(employee => employee.EmployeeId).UseIdentityByDefaultColumn();

        builder.Property(employee => employee.LastName).HasMaxLength(20).IsRequired();
        builder.Property(employee => employee.FirstName).HasMaxLength(10).IsRequired();
        builder.Property(employee => employee.Title).HasMaxLength(30);
        builder.Property(employee => employee.TitleOfCourtesy).HasMaxLength(25);
        builder.Property(employee => employee.Address).HasMaxLength(60);
        builder.Property(employee => employee.City).HasMaxLength(15);
        builder.Property(employee => employee.Region).HasMaxLength(15);
        builder.Property(employee => employee.PostalCode).HasMaxLength(10);
        builder.Property(employee => employee.Country).HasMaxLength(15);
        builder.Property(employee => employee.HomePhone).HasMaxLength(24);
        builder.Property(employee => employee.Extension).HasMaxLength(4);
        builder.Property(employee => employee.Photo).HasMaxLength(500);
        builder.Property(employee => employee.Notes).HasColumnType("text");

        builder.HasOne(employee => employee.Manager)
            .WithMany()
            .HasForeignKey(employee => employee.ReportsTo)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // I1 e I2 del modelo.
        builder.HasIndex(employee => employee.LastName);
        builder.HasIndex(employee => employee.PostalCode);
    }
}
