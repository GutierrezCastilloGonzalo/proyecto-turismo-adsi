using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class ReversalReasonConfiguration : BaseEntityConfiguration<ReversalReason>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ReversalReason> builder)
    {
        builder.ToTable("reversal_reasons", "sales");

        builder.Property(x => x.Name).HasMaxLength(ReversalReason.NameMaxLength).IsRequired();

        builder.HasIndex(x => x.Name).IsUnique();
    }
}
