using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using People.Domain.Entities;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class SellerConfiguration : BaseEntityConfiguration<Seller>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Seller> builder)
    {
        builder.ToTable("sellers", "sales");

        builder
            .HasOne(x => x.Person)
            .WithMany()
            .HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("sellers_person_fkey");

        builder.Property(x => x.AccountId);

        builder.HasIndex(x => x.PersonId).IsUnique();
        builder.HasIndex(x => x.AccountId).IsUnique().HasFilter("\"AccountId\" IS NOT NULL");
    }
}
