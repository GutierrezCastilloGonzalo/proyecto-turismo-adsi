using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Configuration;

public sealed class AccountConfiguration : BaseEntityConfiguration<Account>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", "auth");

        builder.Property(a => a.Email).HasMaxLength(256).IsRequired();
        builder.Property(a => a.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(a => a.MustChangePassword).IsRequired();
        builder.Property(a => a.IsSystemSeed).IsRequired();
        builder.Property(a => a.AccessFailedCount).HasDefaultValue(0).IsRequired();
        builder.Property(a => a.LockoutEnd);
        builder.Property(a => a.PasswordResetNonce).HasMaxLength(64);

        builder.HasIndex(a => a.Email).IsUnique().HasFilter("\"IsActive\" = TRUE");
        builder
            .HasIndex(a => a.PersonId)
            .IsUnique()
            .HasFilter("\"PersonId\" IS NOT NULL AND \"IsActive\" = TRUE");

        builder
            .HasMany(a => a.Sessions)
            .WithOne()
            .HasForeignKey(s => s.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Navigation(a => a.Sessions)
            .HasField("_sessions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
