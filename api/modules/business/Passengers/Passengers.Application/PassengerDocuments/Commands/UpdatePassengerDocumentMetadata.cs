using FluentValidation;
using MediatR;
using Passengers.Application.PassengerDocuments.Dtos;
using Passengers.Domain.Entities;
using Passengers.Domain.Enums;
using Passengers.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Passengers.Application.PassengerDocuments.Commands;

public sealed record UpdatePassengerDocumentMetadataCommand(
    Guid PassengerId,
    Guid DocumentId,
    PassengerDocumentType DocumentType,
    string? DocumentNumber,
    DateOnly? ExpirationDate
) : IRequest<PassengerDocumentResponse>;

public sealed class UpdatePassengerDocumentMetadataCommandValidator
    : AbstractValidator<UpdatePassengerDocumentMetadataCommand>
{
    public UpdatePassengerDocumentMetadataCommandValidator()
    {
        RuleFor(x => x.PassengerId).NotEmpty();
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x.DocumentNumber).MaximumLength(PassengerDocument.DocumentNumberMaxLength);
    }
}

public sealed class UpdatePassengerDocumentMetadataCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdatePassengerDocumentMetadataCommand> validator,
    IPassengerDocumentRepository documents
)
    : CommandHandler<UpdatePassengerDocumentMetadataCommand, PassengerDocumentResponse>(
        uow,
        validator
    )
{
    protected override async Task<PassengerDocumentResponse> Execute(
        UpdatePassengerDocumentMetadataCommand request,
        CancellationToken ct
    )
    {
        var entity = await documents.FindByIdAsync(request.DocumentId, ct);
        // La pertenencia se valida siempre: un documento del pasajero A no se alcanza por la ruta
        // del pasajero B.
        if (entity is null || entity.PassengerId != request.PassengerId)
            throw new NotFoundException(
                $"Documento con Id '{request.DocumentId}' no encontrado para el pasajero '{request.PassengerId}'."
            );

        entity.UpdateMetadata(request.DocumentType, request.DocumentNumber, request.ExpirationDate);

        return entity.ToResponse();
    }
}
