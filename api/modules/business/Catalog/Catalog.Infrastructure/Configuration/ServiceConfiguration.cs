using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class ServiceConfiguration : BaseEntityConfiguration<Service>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Service> builder)
    {
        // Sin HasQueryFilter: el soft-delete se filtra explícito en el molde de lectura.
        // Casi sin columnas propias: el nombre vive en i18n.entity_translations; ServiceType es
        // el discriminador que declara qué unidades comerciales acepta (ver BillingRules).
        builder.ToTable(
            "services",
            "catalog",
            t =>
            {
                t.HasCheckConstraint(
                    "services_service_type_check",
                    "\"ServiceType\" IN ('TRANSPORT', 'TICKET', 'GUIDE', 'MEAL', 'LODGING', 'OTHER')"
                );
            }
        );

        builder.Property(x => x.ServiceType).HasMaxLength(20).IsRequired();
    }
}
