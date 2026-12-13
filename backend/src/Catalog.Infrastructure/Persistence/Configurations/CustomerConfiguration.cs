using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

/// <summary>Tabla Customers (ED-08, R12I). Solo CompanyName es obligatorio (S-19).</summary>
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.CustomerId);
        builder.Property(customer => customer.CustomerId).UseIdentityByDefaultColumn();

        builder.Property(customer => customer.CompanyName).HasMaxLength(40).IsRequired();
        builder.Property(customer => customer.ContactName).HasMaxLength(30);
        builder.Property(customer => customer.ContactTitle).HasMaxLength(30);
        builder.Property(customer => customer.Address).HasMaxLength(60);
        builder.Property(customer => customer.City).HasMaxLength(15);
        builder.Property(customer => customer.Region).HasMaxLength(15);
        builder.Property(customer => customer.PostalCode).HasMaxLength(10);
        builder.Property(customer => customer.Country).HasMaxLength(15);
        builder.Property(customer => customer.Phone).HasMaxLength(24);
        builder.Property(customer => customer.Fax).HasMaxLength(24);

        // I1 a I4 del modelo.
        builder.HasIndex(customer => customer.City);
        builder.HasIndex(customer => customer.CompanyName);
        builder.HasIndex(customer => customer.PostalCode);
        builder.HasIndex(customer => customer.Region);
    }
}
