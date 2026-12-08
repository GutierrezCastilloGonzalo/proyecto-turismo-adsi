using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>Rol comercial 1:1 sobre una Person (quien paga). Idioma de cotización en LanguageId.</summary>
public sealed class Customer : AggregateRoot
{
    public Guid PersonId { get; private set; }
    public People.Domain.Entities.Person Person { get; private set; } = null!;
    public Guid LanguageId { get; private set; }
    public Catalog.Domain.Entities.Language Language { get; private set; } = null!;

    private Customer() { }

    public Customer(Guid personId, Guid languageId)
    {
        DomainException.ThrowIf(personId == Guid.Empty, "La persona es obligatoria.");
        DomainException.ThrowIf(languageId == Guid.Empty, "El idioma es obligatorio.");
        PersonId = personId;
        LanguageId = languageId;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateLanguage(Guid languageId)
    {
        DomainException.ThrowIf(languageId == Guid.Empty, "El idioma es obligatorio.");
        LanguageId = languageId;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
