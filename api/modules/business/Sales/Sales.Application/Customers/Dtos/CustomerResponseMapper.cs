using People.Domain.Entities;
using Sales.Application.Dtos;
using Sales.Domain.Entities;

namespace Sales.Application.Customers.Dtos;

public static class CustomerResponseMapper
{
    public static CustomerResponse ToResponse(
        this Customer entity,
        Person? person = null,
        string languageCode = "",
        string languageName = ""
    )
    {
        person ??= entity.Person;
        if (string.IsNullOrEmpty(languageCode))
            languageCode = entity.Language?.Code ?? "";
        if (string.IsNullOrEmpty(languageName))
            languageName = entity.Language?.Name ?? "";
        var (kind, documentType, documentNumber) = person switch
        {
            NaturalPerson n => (
                "Natural",
                n.DocumentType == People.Domain.Enums.IdDocumentType.Dni ? "DNI" : "PASSPORT",
                n.DocumentNumber
            ),
            LegalEntity l => ("Legal", "RUC", l.Ruc),
            _ => ("Natural", (string?)null, (string?)null),
        };

        return new CustomerResponse(
            entity.Id,
            entity.PersonId,
            kind,
            person?.DisplayName ?? string.Empty,
            documentType,
            documentNumber,
            entity.LanguageId,
            languageCode,
            languageName,
            person?.PrimaryPhone?.Number,
            person?.PrimaryEmail?.Email,
            person
                ?.Phones.Select(p => new PhoneResponse(
                    p.Id,
                    p.Number,
                    p.Type.ToString(),
                    p.IsPrimary
                ))
                .ToList()
                ?? [],
            person
                ?.ContactEmails.Select(e => new EmailResponse(
                    e.Id,
                    e.Email,
                    e.Type.ToString(),
                    e.IsPrimary
                ))
                .ToList()
                ?? [],
            person
                ?.Addresses.Select(a => new AddressResponse(
                    a.Id,
                    a.Line,
                    a.Label,
                    a.Reference,
                    a.PostalCode,
                    a.UbigeoSunat,
                    a.IsDefault,
                    a.IsDocumentAddress
                ))
                .ToList()
                ?? [],
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );
    }
}
