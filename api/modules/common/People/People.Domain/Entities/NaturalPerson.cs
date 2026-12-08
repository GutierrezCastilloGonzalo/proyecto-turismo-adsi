using People.Domain.Enums;
using Setup.Domain.Exceptions;

namespace People.Domain.Entities;

public class NaturalPerson : Person
{
    public string FirstName { get; private set; } = null!;
    public string? FirstLastName { get; private set; }
    public string? SecondLastName { get; private set; }
    public IdDocumentType DocumentType { get; private set; }
    public string DocumentNumber { get; private set; } = null!;
    public string NormalizedDocumentNumber { get; private set; } = null!;

    public override string DisplayName
    {
        get
        {
            var parts = new[] { FirstName, FirstLastName, SecondLastName }.Where(p =>
                !string.IsNullOrWhiteSpace(p)
            );
            return string.Join(' ', parts);
        }
    }

    private NaturalPerson() { }

    public NaturalPerson(
        string firstName,
        IdDocumentType documentType,
        string documentNumber,
        string? firstLastName = null,
        string? secondLastName = null
    )
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(firstName), "El nombre es obligatorio.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(documentNumber),
            "El número de documento es obligatorio."
        );
        FirstName = firstName.Trim();
        FirstLastName = NormalizeOptional(firstLastName, 100);
        SecondLastName = NormalizeOptional(secondLastName, 100);
        ChangeDocument(documentType, documentNumber);
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public void UpdateName(string firstName, string? firstLastName, string? secondLastName)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(firstName), "El nombre es obligatorio.");
        FirstName = firstName.Trim();
        FirstLastName = NormalizeOptional(firstLastName, 100);
        SecondLastName = NormalizeOptional(secondLastName, 100);
        TouchUpdatedAt();
    }

    public void ChangeDocument(IdDocumentType documentType, string documentNumber)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(documentNumber),
            "El número de documento es obligatorio."
        );
        DocumentType = documentType;
        DocumentNumber = documentNumber.Trim();
        NormalizedDocumentNumber = NormalizeDocument(documentNumber);
        TouchUpdatedAt();
    }

    public static string NormalizeDocument(string value) =>
        new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
}
