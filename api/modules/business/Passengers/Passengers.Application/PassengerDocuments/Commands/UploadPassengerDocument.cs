using FluentValidation;
using MediatR;
using Passengers.Application.PassengerDocuments.Dtos;
using Passengers.Domain.Entities;
using Passengers.Domain.Enums;
using Passengers.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Storage.Abstractions;

namespace Passengers.Application.PassengerDocuments.Commands;

public sealed record UploadPassengerDocumentCommand(
    Guid PassengerId,
    PassengerDocumentType DocumentType,
    string? DocumentNumber,
    DateOnly? ExpirationDate,
    StorageFileDto File
) : IRequest<PassengerDocumentResponse>;

public sealed class UploadPassengerDocumentCommandValidator
    : AbstractValidator<UploadPassengerDocumentCommand>
{
    public UploadPassengerDocumentCommandValidator()
    {
        RuleFor(x => x.PassengerId).NotEmpty();
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x.DocumentNumber).MaximumLength(PassengerDocument.DocumentNumberMaxLength);
        RuleFor(x => x.File).NotNull();
        RuleFor(x => x.File.Buffer)
            .NotEmpty()
            .WithMessage("El archivo está vacío.")
            .When(x => x.File is not null);
    }
}

/// <summary>
/// Sube el documento a R2 y crea su fila. Tamaño y MIME los valida UploadForEntityAsync contra
/// el [FileConfig] de PassengerDocument.File.
/// </summary>
public sealed class UploadPassengerDocumentCommandHandler(
    IUnitOfWork uow,
    IValidator<UploadPassengerDocumentCommand> validator,
    IPassengerDocumentRepository documents,
    IPassengerRepository passengers,
    IStorageService storage
) : CommandHandler<UploadPassengerDocumentCommand, PassengerDocumentResponse>(uow, validator)
{
    protected override async Task<PassengerDocumentResponse> Execute(
        UploadPassengerDocumentCommand request,
        CancellationToken ct
    )
    {
        var passenger = await passengers.FindByIdAsync(request.PassengerId, ct);
        if (passenger is null)
            throw new NotFoundException($"Pasajero con Id '{request.PassengerId}' no encontrado.");

        // Se sube ANTES de commitear, nunca después: el bucket y Postgres no son atómicos, y un
        // 409-después-del-upload dejaría un huérfano evitable. Al revés (fila primero) es peor:
        // quedaría apuntando a una URL inexistente. El Guid pasado es el del PASAJERO, no el del
        // documento: StorageBasePath es "passengers/{id}/documents".
        var stored = await storage.UploadForEntityAsync<PassengerDocument>(
            request.PassengerId,
            x => x.File,
            request.File,
            ct
        );

        var entity = new PassengerDocument(
            request.PassengerId,
            request.DocumentType,
            request.DocumentNumber,
            request.ExpirationDate,
            stored
        );

        documents.Add(entity);

        return entity.ToResponse();
    }
}
