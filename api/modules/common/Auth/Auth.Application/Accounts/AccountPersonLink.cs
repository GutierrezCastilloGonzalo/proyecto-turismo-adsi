using Auth.Application.Dtos;
using People.Domain.Entities;
using People.Domain.Enums;
using People.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts;

internal static class AccountPersonLink
{
    public static IdDocumentType ParseDocument(string? documentType) =>
        documentType?.Trim().ToUpperInvariant() switch
        {
            "PASSPORT" => IdDocumentType.Passport,
            "DNI" => IdDocumentType.Dni,
            _ => throw new DomainException("El tipo de documento debe ser DNI o PASSPORT."),
        };

    public static string ToApiDocumentType(IdDocumentType type) =>
        type == IdDocumentType.Passport ? "PASSPORT" : "DNI";

    public static NaturalPersonProfileDto ToProfileDto(NaturalPerson person) =>
        new(
            person.Id,
            person.FirstName,
            person.FirstLastName,
            person.SecondLastName,
            ToApiDocumentType(person.DocumentType),
            person.DocumentNumber,
            person.DisplayName
        );

    public static async Task<NaturalPerson> ResolveNaturalAsync(
        IPersonRepository persons,
        string firstName,
        string? firstLastName,
        string? secondLastName,
        string documentType,
        string documentNumber,
        CancellationToken ct
    )
    {
        var type = ParseDocument(documentType);
        var normalized = NaturalPerson.NormalizeDocument(documentNumber);
        var existing = await persons.FindNaturalByDocumentAsync(type, normalized, ct);
        if (existing is null)
        {
            var created = new NaturalPerson(
                firstName,
                type,
                documentNumber,
                firstLastName,
                secondLastName
            );
            persons.Add(created);
            return created;
        }

        existing.UpdateName(firstName, firstLastName, secondLastName);
        existing.ChangeDocument(type, documentNumber);
        return existing;
    }
}
