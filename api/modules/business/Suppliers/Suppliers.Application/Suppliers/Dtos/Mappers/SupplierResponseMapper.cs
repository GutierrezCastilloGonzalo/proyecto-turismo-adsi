using People.Domain.Entities;
using People.Domain.Enums;
using Suppliers.Domain.Entities;

namespace Suppliers.Application.Suppliers.Dtos;

public static class SupplierResponseMapper
{
    public static SupplierResponse ToResponse(
        this Supplier entity,
        People.Domain.Entities.Person? person = null
    )
    {
        person ??= entity.Person;
        var (kind, documentType, documentNumber) = person switch
        {
            NaturalPerson n => (
                "Natural",
                n.DocumentType == IdDocumentType.Dni ? "DNI" : "PASSPORT",
                n.DocumentNumber
            ),
            LegalEntity l => ("Legal", "RUC", l.Ruc),
            _ => ("Natural", (string?)null, (string?)null),
        };

        return new SupplierResponse(
            entity.Id,
            entity.PersonId,
            kind,
            person?.DisplayName ?? string.Empty,
            documentType,
            documentNumber,
            entity.CategoryId,
            entity.Category?.Name ?? string.Empty,
            entity.Category?.ColorHex,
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
