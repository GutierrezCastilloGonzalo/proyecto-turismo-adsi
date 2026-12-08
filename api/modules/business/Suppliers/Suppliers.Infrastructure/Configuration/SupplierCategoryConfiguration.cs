using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;
using Suppliers.Domain.Entities;

namespace Suppliers.Infrastructure.Configuration;

public sealed class SupplierCategoryConfiguration : BaseEntityConfiguration<SupplierCategory>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupplierCategory> builder)
    {
        builder.ToTable("supplier_categories", "suppliers");

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ColorHex).HasMaxLength(7);

        builder.HasIndex(x => x.Name).IsUnique().HasFilter("\"IsActive\" = TRUE");
    }
}
