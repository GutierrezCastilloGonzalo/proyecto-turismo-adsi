using Correspondence.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Configuration;

namespace Correspondence.Infrastructure.Configuration;

public sealed class EmailMessageConfiguration : BaseEntityConfiguration<EmailMessage>
{
    protected override void ConfigureEntity(EntityTypeBuilder<EmailMessage> builder)
    {
        builder.ToTable("email_messages", "correspondence");

        builder.Property(x => x.ThreadId).IsRequired();
        builder.Property(x => x.MailboxAccountId).IsRequired();
        builder.Property(x => x.Direction).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ProviderMessageId).HasMaxLength(500);
        builder.Property(x => x.InReplyTo).HasMaxLength(500);
        builder.Property(x => x.References).HasMaxLength(2_000);
        builder.Property(x => x.FromAddress).HasMaxLength(320).IsRequired();
        builder.Property(x => x.ToAddress).HasMaxLength(320).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(300).IsRequired();
        builder.Property(x => x.BodyText).HasMaxLength(20_000).IsRequired();
        builder.Property(x => x.BodyHtml).HasMaxLength(50_000);
        builder.Property(x => x.SentAt);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(1_000);

        builder.HasIndex(x => new { x.ThreadId, x.CreatedAt });
        builder
            .HasIndex(x => new { x.MailboxAccountId, x.ProviderMessageId })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE AND \"ProviderMessageId\" IS NOT NULL");
    }
}
