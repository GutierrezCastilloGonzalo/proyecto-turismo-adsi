using People.Domain.Enums;

namespace Suppliers.Application.Suppliers.Dtos;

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

public sealed record CreateSupplierRequest(
    string Kind,
    string DisplayName,
    Guid CategoryId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
);

public sealed record UpdateSupplierRequest(
    string Kind,
    string DisplayName,
    Guid CategoryId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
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

public sealed record SupplierResponse(
    Guid Id,
    Guid PersonId,
    string Kind,
    string BusinessName,
    string? DocumentType,
    string? DocumentNumber,
    Guid CategoryId,
    string CategoryName,
    string? CategoryColorHex,
    string? Phone,
    string? Email,
    IReadOnlyList<PhoneResponse> Phones,
    IReadOnlyList<EmailResponse> Emails,
    IReadOnlyList<AddressResponse> Addresses,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);
