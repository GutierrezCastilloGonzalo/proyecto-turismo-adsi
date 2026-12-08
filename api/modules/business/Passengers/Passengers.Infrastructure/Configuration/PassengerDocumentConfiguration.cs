using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passengers.Domain.Entities;
using Setup.Infrastructure.Configuration;
using Storage.Domain.ValueObjects;

namespace Passengers.Infrastructure.Configuration;

public sealed class PassengerDocumentConfiguration : BaseEntityConfiguration<PassengerDocument>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PassengerDocument> builder)
    {
        builder.ToTable("passenger_documents", "passengers");

        builder.Property(x => x.DocumentType).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder
            .Property(x => x.DocumentNumber)
            .HasMaxLength(PassengerDocument.DocumentNumberMaxLength);

        // El StoredFile entra como jsonb dentro de la fila. El comparer es obligatorio: sin él EF
        // compara la referencia y no detecta cambios dentro del VO.
        builder
            .Property(x => x.File)
            .HasConversion(Jsonb.Conv<StoredFile>(), Jsonb.Cmp<StoredFile>())
            .HasColumnType("jsonb")
            .IsRequired();

        builder
            .HasOne(x => x.Passenger)
            .WithMany()
            .HasForeignKey(x => x.PassengerId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("passenger_documents_passenger_fkey");

        builder.HasIndex(x => x.PassengerId);
    }
}
