using People.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace People.Domain.Entities;

public class ContactEmail : BaseEntity
{
    public Guid PersonId { get; private set; }
    public string Email { get; private set; } = null!;
    public ContactEmailType Type { get; private set; }
    public bool IsPrimary { get; private set; }

    private ContactEmail() { }

    public ContactEmail(Guid personId, string email, ContactEmailType type, bool isPrimary)
    {
        DomainException.ThrowIf(personId == Guid.Empty, "PersonId inválido.");
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(email), "El correo es obligatorio.");
        DomainException.ThrowIf(!email.Contains('@'), "El correo no es válido.");
        PersonId = personId;
        Email = email.Trim().ToLowerInvariant();
        Type = type;
        IsPrimary = isPrimary;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    internal void UnmarkPrimary() => IsPrimary = false;

    internal void MarkPrimary() => IsPrimary = true;

    internal void UpdateDetails(string email, ContactEmailType type)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(email), "El correo es obligatorio.");
        DomainException.ThrowIf(!email.Contains('@'), "El correo no es válido.");
        Email = email.Trim().ToLowerInvariant();
        Type = type;
    }
}
