using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Suppliers.Domain.Entities;

namespace Suppliers.Infrastructure.Configuration;

public sealed class SupplierServiceConfiguration : IEntityTypeConfiguration<SupplierService>
{
    public void Configure(EntityTypeBuilder<SupplierService> builder)
    {
        builder.ToTable(
            "supplier_services",
            "suppliers",
            t => t.HasCheckConstraint("supplier_services_cost_check", "\"NetCost\" >= 0")
        );

        builder.HasKey(x => new { x.SupplierId, x.ServiceId });

        builder
            .HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("supplier_services_supplier_fkey");

        builder
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("supplier_services_service_fkey");

        builder
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("supplier_services_currency_fkey");

        builder.Property(x => x.NetCost).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired();

        builder.HasIndex(x => x.ServiceId);
        builder.HasIndex(x => x.CurrencyId);
    }
}
