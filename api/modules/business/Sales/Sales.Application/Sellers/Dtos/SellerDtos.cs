using Sales.Application.Dtos;

namespace Sales.Application.Sellers.Dtos;

public sealed record CreateSellerRequest(
    string DisplayName,
    string? DocumentType,
    string? DocumentNumber,
    Guid? AccountId,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
);

public sealed record UpdateSellerRequest(
    string DisplayName,
    string? DocumentType,
    string? DocumentNumber,
    Guid? AccountId,
    IReadOnlyList<PhoneInput>? Phones,
    IReadOnlyList<EmailInput>? Emails,
    IReadOnlyList<AddressInput>? Addresses
);

public sealed record SellerResponse(
    Guid Id,
    Guid PersonId,
    string DisplayName,
    string? DocumentType,
    string? DocumentNumber,
    Guid? AccountId,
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
