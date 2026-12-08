using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Configuration;

public sealed class AccountPreferencesConfiguration : BaseEntityConfiguration<AccountPreferences>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AccountPreferences> builder)
    {
        builder.ToTable("account_preferences", "auth");

        builder.Property(p => p.AccountId).IsRequired();
        builder.Property(p => p.LauncherAppOrder).HasColumnType("jsonb").IsRequired();
        builder.Property(p => p.PinnedDockAppIds).HasColumnType("jsonb").IsRequired();
        builder.Property(p => p.MaxPinnedDockApps).HasDefaultValue(8).IsRequired();
        builder.Property(p => p.Theme).HasMaxLength(20).HasDefaultValue("light").IsRequired();
        builder.Property(p => p.IsDockVisible).HasDefaultValue(false).IsRequired();
        builder.Property(p => p.DockTransparency).HasDefaultValue(20).IsRequired();

        builder.HasIndex(p => p.AccountId).IsUnique();

        builder
            .HasOne<Account>()
            .WithOne()
            .HasForeignKey<AccountPreferences>(p => p.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
