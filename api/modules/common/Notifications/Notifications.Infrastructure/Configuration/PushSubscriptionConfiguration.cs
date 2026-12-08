using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Configuration;

public sealed class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("push_subscriptions", "notifications");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.AccountId).IsRequired();
        builder.Property(e => e.Endpoint).IsRequired().HasMaxLength(500);
        builder.Property(e => e.P256dh).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Auth).IsRequired().HasMaxLength(100);
        builder.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(e => e.AccountId);
        builder.HasIndex(e => e.Endpoint).IsUnique();
    }
}
