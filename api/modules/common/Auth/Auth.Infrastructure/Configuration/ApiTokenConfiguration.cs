using Auth.Domain.Entities;
using Auth.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Configuration;

public sealed class ApiTokenConfiguration : BaseEntityConfiguration<ApiToken>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApiToken> builder)
    {
        builder.ToTable("api_tokens", "auth");
        builder.Property(t => t.AccountId).IsRequired();
        builder.Property(t => t.SessionId).IsRequired();
        builder.Property(t => t.Kind).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(t => t.ExpiresAt).IsRequired();
        builder.Property(t => t.RevokedAt);

        builder.HasIndex(t => t.TokenHash);
        builder.HasIndex(t => new { t.AccountId, t.Kind });
        builder.HasIndex(t => t.SessionId);

        builder
            .HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne<Session>()
            .WithMany()
            .HasForeignKey(t => t.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
