using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using People.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace People.Infrastructure.Configuration;

public sealed class PersonConfiguration : BaseEntityConfiguration<Person>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("people", "people");
        builder.Ignore(e => e.DisplayName);
        builder.Ignore(e => e.DefaultAddress);
        builder.Ignore(e => e.DocumentAddress);
        builder.Ignore(e => e.PrimaryPhone);
        builder.Ignore(e => e.PrimaryEmail);

        builder
            .HasMany(e => e.Addresses)
            .WithOne()
            .HasForeignKey(a => a.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(e => e.Phones)
            .WithOne()
            .HasForeignKey(p => p.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(e => e.ContactEmails)
            .WithOne()
            .HasForeignKey(e => e.PersonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Metadata.FindNavigation(nameof(Person.Addresses))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Metadata.FindNavigation(nameof(Person.Phones))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Metadata.FindNavigation(nameof(Person.ContactEmails))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(e => e.Addresses).AutoInclude();
        builder.Navigation(e => e.Phones).AutoInclude();
        builder.Navigation(e => e.ContactEmails).AutoInclude();
    }
}

public sealed class NaturalPersonConfiguration : IEntityTypeConfiguration<NaturalPerson>
{
    /// <summary>
    /// Nombre de la shadow property que replica <see cref="Setup.Domain.Entities.BaseEntity.IsActive"/>
    /// (definida en la tabla padre "people") dentro de "natural_persons". Es puramente un truco de
    /// persistencia: permite un índice único parcial "activo" a nivel de esta tabla hija, algo que
    /// Postgres no puede expresar contra una columna de otra tabla (TPT). Ver
    /// <see cref="People.Infrastructure.Interceptors.PersonChildActiveSyncInterceptor"/> para el
    /// mecanismo que la mantiene sincronizada con Person.IsActive en cada SaveChanges.
    /// </summary>
    public const string ShadowIsActiveProperty = "ChildIsActive";

    /// <summary>Nombre de la columna física para <see cref="ShadowIsActiveProperty"/> — usar este
    /// valor (no el nombre de la propiedad) en cualquier SQL crudo (p. ej. HasFilter).</summary>
    public const string ShadowIsActiveColumn = "IsActive";

    public void Configure(EntityTypeBuilder<NaturalPerson> builder)
    {
        builder.ToTable("natural_persons", "people");
        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(255);
        builder.Property(e => e.FirstLastName).HasMaxLength(100);
        builder.Property(e => e.SecondLastName).HasMaxLength(100);
        builder.Property(e => e.DocumentType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.DocumentNumber).IsRequired().HasMaxLength(50);
        builder.Property(e => e.NormalizedDocumentNumber).IsRequired().HasMaxLength(50);

        builder
            .Property<bool>(ShadowIsActiveProperty)
            .HasColumnName(ShadowIsActiveColumn)
            .HasDefaultValue(true);

        builder
            .HasIndex(e => new { e.DocumentType, e.NormalizedDocumentNumber })
            .IsUnique()
            .HasFilter($"\"{ShadowIsActiveColumn}\" = TRUE");
    }
}

public sealed class LegalEntityConfiguration : IEntityTypeConfiguration<LegalEntity>
{
    /// <summary>Ver <see cref="NaturalPersonConfiguration.ShadowIsActiveProperty"/>.</summary>
    public const string ShadowIsActiveProperty = "ChildIsActive";

    /// <summary>Ver <see cref="NaturalPersonConfiguration.ShadowIsActiveColumn"/>.</summary>
    public const string ShadowIsActiveColumn = "IsActive";

    public void Configure(EntityTypeBuilder<LegalEntity> builder)
    {
        builder.ToTable("legal_entities", "people");
        builder.Property(e => e.LegalName).IsRequired().HasMaxLength(255);
        builder.Property(e => e.Ruc).IsRequired().HasMaxLength(11);

        builder
            .Property<bool>(ShadowIsActiveProperty)
            .HasColumnName(ShadowIsActiveColumn)
            .HasDefaultValue(true);

        builder.HasIndex(e => e.Ruc).IsUnique().HasFilter($"\"{ShadowIsActiveColumn}\" = TRUE");
        builder.HasIndex(e => e.LegalName);
    }
}

public sealed class AddressConfiguration : BaseEntityConfiguration<Address>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("addresses", "people");
        builder.Property(e => e.Line).IsRequired().HasMaxLength(500);
        builder.Property(e => e.Label).HasMaxLength(80);
        builder.Property(e => e.Reference).HasMaxLength(300);
        builder.Property(e => e.PostalCode).HasMaxLength(20);
        builder.Property(e => e.UbigeoSunat).HasMaxLength(6);
        builder.HasIndex(e => e.PersonId);
    }
}

public sealed class PhoneConfiguration : BaseEntityConfiguration<Phone>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Phone> builder)
    {
        builder.ToTable("phones", "people");
        builder.Property(e => e.Number).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(e => e.PersonId);
    }
}

public sealed class ContactEmailConfiguration : BaseEntityConfiguration<ContactEmail>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ContactEmail> builder)
    {
        builder.ToTable("contact_emails", "people");
        builder.Property(e => e.Email).IsRequired().HasMaxLength(255);
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(e => e.PersonId);
    }
}
