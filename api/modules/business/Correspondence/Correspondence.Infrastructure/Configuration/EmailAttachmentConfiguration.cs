using Correspondence.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Configuration;

namespace Correspondence.Infrastructure.Configuration;

public sealed class EmailAttachmentConfiguration : BaseEntityConfiguration<EmailAttachment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<EmailAttachment> builder)
    {
        builder.ToTable("email_attachments", "correspondence");

        builder.Property(x => x.MessageId).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(200).IsRequired();
        builder.Property(x => x.SizeBytes).IsRequired();
        builder.Property(x => x.StorageUrl).HasMaxLength(1_000);

        builder.HasIndex(x => x.MessageId);
    }
}
