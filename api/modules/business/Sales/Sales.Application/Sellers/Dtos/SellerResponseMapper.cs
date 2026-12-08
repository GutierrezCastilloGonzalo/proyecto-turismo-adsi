using People.Domain.Entities;
using Sales.Application.Dtos;
using Sales.Domain.Entities;

namespace Sales.Application.Sellers.Dtos;

public static class SellerResponseMapper
{
    public static SellerResponse ToResponse(this Seller entity, Person? person = null)
    {
        person ??= entity.Person;
        NaturalPerson? natural = person as NaturalPerson;
        var documentType =
            natural is null ? null
            : natural.DocumentType == People.Domain.Enums.IdDocumentType.Dni ? "DNI"
            : "PASSPORT";

        return new SellerResponse(
            entity.Id,
            entity.PersonId,
            person?.DisplayName ?? string.Empty,
            documentType,
            natural?.DocumentNumber,
            entity.AccountId,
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
