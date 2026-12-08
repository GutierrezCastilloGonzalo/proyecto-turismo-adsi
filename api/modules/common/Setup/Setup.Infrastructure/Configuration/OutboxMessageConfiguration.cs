using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Domain.Outbox;
using Setup.Infrastructure.Persistence;

namespace Setup.Infrastructure.Configuration;

public sealed class OutboxMessageConfiguration : BaseEntityConfiguration<OutboxMessage>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages", "setup");
        // ValueGeneratedOnAdd en BaseEntity no genera DEFAULT en Postgres → INSERT sin CreatedAt.
        builder.Property(x => x.CreatedAt).ValueGeneratedNever();
        builder.Property(x => x.Type).HasMaxLength(512).IsRequired();
        builder.Property(x => x.Payload).HasColumnType("text").IsRequired();
        builder.Property(x => x.OccurredAt).IsRequired();
        builder.Property(x => x.ProcessedAt);
        builder.Property(x => x.LastError).HasMaxLength(2000);
        builder.Property(x => x.Attempts).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.AvailableAt).IsRequired();
        builder.Property(x => x.LockedUntil);
        builder.Property(x => x.LockedBy).HasMaxLength(128);
        builder.Property(x => x.DeduplicationKey).HasMaxLength(256);
        builder.HasIndex(x => x.ProcessedAt);
        builder.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
        builder.HasIndex(x => new
        {
            x.Status,
            x.AvailableAt,
            x.OccurredAt,
        });
        builder.HasIndex(x => new
        {
            x.ProcessedAt,
            x.LockedUntil,
            x.OccurredAt,
        });
        builder.HasIndex(x => x.DeduplicationKey);
    }
}
