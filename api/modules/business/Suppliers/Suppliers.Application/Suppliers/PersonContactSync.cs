using People.Domain.Entities;
using People.Domain.Enums;

namespace Suppliers.Application.Suppliers;

internal static class PersonContactSync
{
    public static void Apply(
        Person person,
        IReadOnlyList<Dtos.PhoneInput>? phones,
        IReadOnlyList<Dtos.EmailInput>? emails,
        IReadOnlyList<Dtos.AddressInput>? addresses
    )
    {
        person.ReplaceContacts(
            (phones ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p.Number))
                .Select(p => (p.Number, p.Type, p.IsPrimary))
                .ToList(),
            (emails ?? [])
                .Where(e => !string.IsNullOrWhiteSpace(e.Email))
                .Select(e => (e.Email, e.Type, e.IsPrimary))
                .ToList(),
            (addresses ?? [])
                .Where(a => !string.IsNullOrWhiteSpace(a.Line))
                .Select(a =>
                    (
                        a.Line,
                        a.Label,
                        a.Reference,
                        a.PostalCode,
                        a.UbigeoSunat,
                        a.IsDefault,
                        a.IsDocumentAddress
                    )
                )
                .ToList()
        );
    }

    public static IdDocumentType ParseNaturalDocument(string? documentType) =>
        documentType?.Trim().ToUpperInvariant() switch
        {
            "PASSPORT" => IdDocumentType.Passport,
            _ => IdDocumentType.Dni,
        };
}
