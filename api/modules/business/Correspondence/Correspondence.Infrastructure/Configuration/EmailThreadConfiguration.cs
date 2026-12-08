using Correspondence.Domain.Entities;
using Correspondence.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Configuration;

namespace Correspondence.Infrastructure.Configuration;

public sealed class EmailThreadConfiguration : BaseEntityConfiguration<EmailThread>
{
    protected override void ConfigureEntity(EntityTypeBuilder<EmailThread> builder)
    {
        builder.ToTable("email_threads", "correspondence");

        builder.Property(x => x.MailboxAccountId).IsRequired();
        builder.Property(x => x.CustomerId);
        builder.Property(x => x.ParticipantEmail).HasMaxLength(320).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(300);
        builder.Property(x => x.LastMessageAt).IsRequired();
        builder.Property(x => x.UnreadCount).HasDefaultValue(0);
        builder.Property(x => x.IsArchived).HasDefaultValue(false);
        builder
            .Property(x => x.Category)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(EmailCategory.Primary);

        // Ya no es único: con threading real por Message-ID/References, el mismo contacto
        // puede tener varios hilos (uno por conversación real), igual que en Gmail.
        builder.HasIndex(x => new { x.MailboxAccountId, x.ParticipantEmail });
        builder.HasIndex(x => new { x.MailboxAccountId, x.LastMessageAt });
        // Soporta el listado paginado por tab (Principal/Social/Promociones/Actualizaciones).
        builder.HasIndex(x => new
        {
            x.MailboxAccountId,
            x.Category,
            x.LastMessageAt,
        });
    }
}
