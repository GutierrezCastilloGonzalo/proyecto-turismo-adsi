using System.Text.Json;
using EmailDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Setup.Domain.ValueObjects;
using Setup.Infrastructure.Configuration;

namespace EmailDelivery.Infrastructure.Configuration;

public sealed class EmailOutboxMessageConfiguration : BaseEntityConfiguration<EmailOutboxMessage>
{
    private static readonly ValueConverter<ActorSnapshot?, string?> ActorConverter = new(
        value => value == null ? null : JsonSerializer.Serialize(value),
        value => value == null ? null : JsonSerializer.Deserialize<ActorSnapshot>(value)
    );

    protected override void ConfigureEntity(EntityTypeBuilder<EmailOutboxMessage> builder)
    {
        builder.ToTable("email_outbox_messages", "email_delivery");
        builder.Property(x => x.BranchId);
        builder.Property(x => x.MessageTypeCode).HasMaxLength(80);
        builder.Property(x => x.MessageTypeLabel).HasMaxLength(120);
        builder.Property(x => x.RelatedEntityType).HasMaxLength(80);
        builder.Property(x => x.RelatedEntityId);
        builder.Property(x => x.DeduplicationKey).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Recipient).HasMaxLength(320);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(300);
        builder.Property(x => x.HtmlBody).IsRequired().HasMaxLength(50_000);
        builder.Property(x => x.PlainTextBody).IsRequired().HasMaxLength(20_000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.MaxAttempts).IsRequired();
        builder.Property(x => x.NextAttemptAt).IsRequired();
        builder.Property(x => x.LeaseId);
        builder.Property(x => x.LockedUntil);
        builder.Property(x => x.LockedBy).HasMaxLength(128);
        builder.Property(x => x.LastError).HasMaxLength(1_000);
        builder.Property(x => x.LastErrorCode).HasMaxLength(100);
        builder.Property(x => x.SkipReason).HasMaxLength(100);
        builder.Property(x => x.ManualRetryCount).HasDefaultValue(0);
        builder
            .Property(x => x.LastManualRetryActor)
            .HasColumnType("jsonb")
            .HasConversion(ActorConverter);
        builder.HasIndex(x => x.DeduplicationKey).IsUnique();
        builder.HasIndex(x => new
        {
            x.Status,
            x.NextAttemptAt,
            x.CreatedAt,
        });
        builder
            .HasIndex(x => new { x.NextAttemptAt, x.CreatedAt })
            .HasFilter("\"IsActive\" = TRUE AND \"Status\" IN ('Pending', 'RetryScheduled')");
        builder
            .HasIndex(x => new { x.LockedUntil, x.CreatedAt })
            .HasFilter("\"IsActive\" = TRUE AND \"Status\" = 'Sending'");
        builder
            .HasIndex(x => new
            {
                x.BranchId,
                x.Status,
                x.CreatedAt,
            })
            .HasFilter("\"IsActive\" = TRUE AND \"BranchId\" IS NOT NULL");
        builder
            .HasIndex(x => new
            {
                x.BranchId,
                x.NextAttemptAt,
                x.CreatedAt,
            })
            .HasFilter(
                "\"IsActive\" = TRUE AND \"BranchId\" IS NOT NULL AND \"Status\" IN ('Pending', 'RetryScheduled')"
            );
    }
}
