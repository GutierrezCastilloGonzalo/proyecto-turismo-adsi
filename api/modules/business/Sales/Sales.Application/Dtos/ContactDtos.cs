using People.Domain.Enums;

namespace Sales.Application.Dtos;

public sealed record PhoneInput(string Number, PhoneType Type, bool IsPrimary);

public sealed record EmailInput(string Email, ContactEmailType Type, bool IsPrimary);

public sealed record AddressInput(
    string Line,
    string? Label,
    string? Reference,
    string? PostalCode,
    string? UbigeoSunat,
    bool IsDefault,
    bool IsDocumentAddress
);

public sealed record PhoneResponse(Guid Id, string Number, string Type, bool IsPrimary);

public sealed record EmailResponse(Guid Id, string Email, string Type, bool IsPrimary);

public sealed record AddressResponse(
    Guid Id,
    string Line,
    string? Label,
    string? Reference,
    string? PostalCode,
    string? UbigeoSunat,
    bool IsDefault,
    bool IsDocumentAddress
);
