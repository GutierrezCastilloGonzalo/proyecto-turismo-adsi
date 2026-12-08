using Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Entities;
using Setup.Domain.ValueObjects;

namespace Notifications.Infrastructure.Configuration;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", "notifications");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.AccountId).IsRequired();
        builder
            .Property(e => e.Content)
            .HasConversion(
                value => NotificationContentJson.Serialize(value),
                value => NotificationContentJson.Deserialize(value)
            )
            .HasColumnType("jsonb")
            .IsRequired();
        builder.Property(e => e.Severity).IsRequired().HasMaxLength(20);
        builder
            .Property(e => e.Action)
            .HasConversion(
                value => value == null ? null : NotificationActionJson.Serialize(value),
                value => NotificationActionJson.Deserialize(value)
            )
            .HasColumnType("jsonb");
        builder
            .Property(e => e.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(NotificationType.General);
        builder
            .Property(e => e.Priority)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(NotificationPriority.Normal);
        builder.Property(e => e.Category).HasMaxLength(50);
        builder.Property(e => e.Title).HasMaxLength(500);
        builder
            .Property(e => e.Actor)
            .HasConversion(
                value => value == null ? null : System.Text.Json.JsonSerializer.Serialize(value),
                value =>
                    value == null
                        ? null
                        : System.Text.Json.JsonSerializer.Deserialize<ActorSnapshot>(value)
            )
            .HasColumnType("jsonb");
        builder.Property(e => e.IsRead).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(e => e.ExpiresAt);

        builder.HasIndex(e => new { e.AccountId, e.CreatedAt }).IsDescending(false, true);

        builder.HasIndex(e => new { e.AccountId, e.IsRead }).HasFilter("\"IsRead\" = false");
    }
}
