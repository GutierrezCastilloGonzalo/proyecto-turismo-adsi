using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Configuration;

public sealed class SessionConfiguration : BaseEntityConfiguration<Session>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("sessions", "auth");

        builder.Property(s => s.AccountId).IsRequired();
        builder.Property(s => s.IpAddress).HasMaxLength(64).IsRequired();
        builder.Property(s => s.UserAgent).HasMaxLength(512);
        builder.Property(s => s.IsPersistent).IsRequired();
        builder.Property(s => s.ExpiresAt).IsRequired();
        builder.Property(s => s.RevokedAt);

        builder.HasIndex(s => s.AccountId);
        builder.HasIndex(s => new { s.Id, s.ExpiresAt });
    }
}
