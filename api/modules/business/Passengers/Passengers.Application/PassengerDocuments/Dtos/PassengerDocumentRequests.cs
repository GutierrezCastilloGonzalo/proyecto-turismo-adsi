using Passengers.Domain.Enums;

namespace Passengers.Application.PassengerDocuments.Dtos;

public sealed record UpdatePassengerDocumentMetadataRequest(
    PassengerDocumentType DocumentType,
    string? DocumentNumber,
    DateOnly? ExpirationDate
);
