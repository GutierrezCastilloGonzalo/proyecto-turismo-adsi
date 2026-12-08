using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passengers.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Passengers.Infrastructure.Configuration;

public sealed class PassengerConfiguration : BaseEntityConfiguration<Passenger>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Passenger> builder)
    {
        builder.ToTable(
            "passengers",
            "passengers",
            t =>
            {
                t.HasCheckConstraint(
                    "passengers_birth_date_check",
                    "\"BirthDate\" IS NULL OR \"BirthDate\" <= CURRENT_DATE"
                );

                // El mismo par que valida el dominio: un número sin tipo no sirve para emitir nada.
                t.HasCheckConstraint(
                    "passengers_document_pair_check",
                    "(\"DocumentType\" IS NULL AND \"DocumentNumber\" IS NULL) "
                        + "OR (\"DocumentType\" IS NOT NULL AND \"DocumentNumber\" IS NOT NULL)"
                );
            }
        );

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("passengers_booking_fkey");

        builder.Property(x => x.FullName).HasMaxLength(Passenger.FullNameMaxLength).IsRequired();
        builder.Property(x => x.Nationality).HasMaxLength(Passenger.NationalityMaxLength);
        builder.Property(x => x.DocumentType).HasMaxLength(Passenger.DocumentTypeMaxLength);
        builder.Property(x => x.DocumentNumber).HasMaxLength(Passenger.DocumentNumberMaxLength);
        builder.Property(x => x.PickupLocation).HasMaxLength(Passenger.PickupLocationMaxLength);
        builder
            .Property(x => x.EmergencyContactName)
            .HasMaxLength(Passenger.EmergencyContactNameMaxLength);
        builder
            .Property(x => x.EmergencyContactPhone)
            .HasMaxLength(Passenger.EmergencyContactPhoneMaxLength);

        // IsComplete es calculado en C# y no baja a SQL: no se mapea ni se puede filtrar por él.
        builder.Ignore(x => x.IsComplete);

        builder.HasIndex(x => x.BookingId);
    }
}
