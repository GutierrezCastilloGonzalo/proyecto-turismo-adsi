using Passengers.Domain.Entities;

namespace Passengers.Application.PassengerDocuments.Dtos;

public static class PassengerDocumentResponseMapper
{
    public static PassengerDocumentResponse ToResponse(this PassengerDocument entity) =>
        new(
            entity.Id,
            entity.PassengerId,
            entity.DocumentType.ToString(),
            entity.DocumentNumber,
            entity.ExpirationDate,
            entity.File.Url,
            entity.File.FileName,
            entity.File.ContentType,
            entity.File.Size,
            entity.File.UploadedAt,
            entity.CreatedAt,
            entity.UpdatedAt
        );
}
