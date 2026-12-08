using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace People.Domain.Entities;

public class Address : BaseEntity
{
    public Guid PersonId { get; private set; }
    public string? Label { get; private set; }
    public string Line { get; private set; } = null!;
    public string? Reference { get; private set; }
    public string? PostalCode { get; private set; }
    public string? UbigeoSunat { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsDocumentAddress { get; private set; }

    private Address() { }

    public Address(
        Guid personId,
        string line,
        string? label = null,
        string? reference = null,
        string? postalCode = null,
        string? ubigeoSunat = null,
        bool isDefault = false,
        bool isDocumentAddress = false
    )
    {
        DomainException.ThrowIf(personId == Guid.Empty, "PersonId inválido.");
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(line), "La dirección es obligatoria.");
        PersonId = personId;
        Line = line.Trim();
        Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
        UbigeoSunat = string.IsNullOrWhiteSpace(ubigeoSunat) ? null : ubigeoSunat.Trim();
        IsDefault = isDefault;
        IsDocumentAddress = isDocumentAddress;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    internal void UnmarkAsDefault() => IsDefault = false;

    internal void MarkAsDefault() => IsDefault = true;

    internal void UnmarkAsDocumentAddress() => IsDocumentAddress = false;

    internal void MarkAsDocumentAddress() => IsDocumentAddress = true;

    internal void UpdateDetails(
        string line,
        string? label,
        string? reference,
        string? postalCode,
        string? ubigeoSunat
    )
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(line), "La dirección es obligatoria.");
        Line = line.Trim();
        Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
        UbigeoSunat = string.IsNullOrWhiteSpace(ubigeoSunat) ? null : ubigeoSunat.Trim();
    }
}
