namespace Passengers.Application.PassengerDocuments.Dtos;

/// <summary>
/// El StoredFile se aplana en Url/FileName/ContentType/Size/UploadedAt, mismo criterio que
/// TourImageResponse: el cliente no necesita conocer la forma del jsonb.
/// </summary>
public sealed record PassengerDocumentResponse(
    Guid Id,
    Guid PassengerId,
    string DocumentType,
    string? DocumentNumber,
    DateOnly? ExpirationDate,
    string Url,
    string FileName,
    string? ContentType,
    long? Size,
    DateTimeOffset? UploadedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
