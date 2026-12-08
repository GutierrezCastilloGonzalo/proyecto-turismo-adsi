using People.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace People.Domain.Entities;

public class Phone : BaseEntity
{
    public Guid PersonId { get; private set; }
    public string Number { get; private set; } = null!;
    public PhoneType Type { get; private set; }
    public bool IsPrimary { get; private set; }

    private Phone() { }

    public Phone(Guid personId, string number, PhoneType type, bool isPrimary)
    {
        DomainException.ThrowIf(personId == Guid.Empty, "PersonId inválido.");
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(number), "El teléfono es obligatorio.");
        PersonId = personId;
        Number = number.Trim();
        Type = type;
        IsPrimary = isPrimary;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    internal void UnmarkPrimary() => IsPrimary = false;

    internal void MarkPrimary() => IsPrimary = true;

    internal void UpdateDetails(string number, PhoneType type)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(number), "El teléfono es obligatorio.");
        Number = number.Trim();
        Type = type;
    }
}
