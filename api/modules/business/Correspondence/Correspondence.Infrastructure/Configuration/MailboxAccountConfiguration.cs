using Correspondence.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Configuration;

namespace Correspondence.Infrastructure.Configuration;

public sealed class MailboxAccountConfiguration : BaseEntityConfiguration<MailboxAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MailboxAccount> builder)
    {
        builder.ToTable("mailbox_accounts", "correspondence");

        builder.Property(x => x.AccountId).IsRequired();
        builder.Property(x => x.EmailAddress).HasMaxLength(320).IsRequired();
        builder.Property(x => x.Provider).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.EncryptedAppPassword).HasMaxLength(4_000).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.LastSyncUid);
        builder.Property(x => x.LastSyncedAt);
        builder.Property(x => x.LastError).HasMaxLength(1_000);

        builder.HasIndex(x => x.AccountId).IsUnique().HasFilter("\"IsActive\" = TRUE");
        builder.HasIndex(x => x.Status);
    }
}
