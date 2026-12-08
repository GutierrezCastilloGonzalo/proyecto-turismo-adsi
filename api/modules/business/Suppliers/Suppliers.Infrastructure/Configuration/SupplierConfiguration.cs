using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using People.Domain.Entities;
using Setup.Infrastructure.Persistence;
using Suppliers.Domain.Entities;

namespace Suppliers.Infrastructure.Configuration;

public sealed class SupplierConfiguration : BaseEntityConfiguration<Supplier>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("suppliers", "suppliers");

        builder
            .HasOne(x => x.Person)
            .WithMany()
            .HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("suppliers_person_fkey");

        builder
            .HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("suppliers_category_fkey");

        builder.HasIndex(x => x.PersonId).IsUnique();
        builder.HasIndex(x => x.CategoryId);
    }
}
