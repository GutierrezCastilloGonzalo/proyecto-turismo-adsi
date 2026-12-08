using Sales.Application.Dtos;

namespace Sales.Application.Customers.Dtos;

public sealed record CreateCustomerRequest(
    string Kind,
    string DisplayName,
    Guid LanguageId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
);

public sealed record UpdateCustomerRequest(
    string Kind,
    string DisplayName,
    Guid LanguageId,
    string? DocumentType,
    string? DocumentNumber,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
);

public sealed record CustomerResponse(
    Guid Id,
    Guid PersonId,
    string Kind,
    string DisplayName,
    string? DocumentType,
    string? DocumentNumber,
    Guid LanguageId,
    string LanguageCode,
    string LanguageName,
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
