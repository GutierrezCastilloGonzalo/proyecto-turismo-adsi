using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Operations.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Operations.Infrastructure.Configuration;

public sealed class IncidentConfiguration : BaseEntityConfiguration<Incident>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable(
            "incidents",
            "operations",
            t =>
            {
                t.HasCheckConstraint(
                    "incidents_status_check",
                    "\"Status\" IN ('OPEN', 'IN_PROGRESS', 'RESOLVED', 'CLOSED')"
                );
                t.HasCheckConstraint(
                    "incidents_cost_check",
                    "\"IncidentCost\" IS NULL OR \"IncidentCost\" >= 0"
                );
            }
        );

        builder.Property(x => x.BookingId).IsRequired();
        builder.Property(x => x.IncidentType).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder
            .Property(x => x.Description)
            .HasMaxLength(Incident.DescriptionMaxLength)
            .IsRequired();
        builder.Property(x => x.IncidentDate).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ActionTaken).HasMaxLength(Incident.ActionTakenMaxLength);
        builder.Property(x => x.IncidentCost).HasPrecision(12, 2);
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder
            .Property(x => x.ResponsiblePerson)
            .HasMaxLength(Incident.ResponsiblePersonMaxLength);

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("incidents_booking_fkey");

        builder
            .HasOne(x => x.Passenger)
            .WithMany()
            .HasForeignKey(x => x.PassengerId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("incidents_passenger_fkey");

        builder.HasIndex(x => x.BookingId);
        builder.HasIndex(x => x.DepartureId);
        builder.HasIndex(x => x.Status);
    }
}
