using FluentValidation;
using MediatR;
using Passengers.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Passengers.Application.PassengerDocuments.Commands;

public sealed record DeletePassengerDocumentCommand(Guid PassengerId, Guid DocumentId) : IRequest;

public sealed class DeletePassengerDocumentCommandValidator
    : AbstractValidator<DeletePassengerDocumentCommand>
{
    public DeletePassengerDocumentCommandValidator()
    {
        RuleFor(x => x.PassengerId).NotEmpty();
        RuleFor(x => x.DocumentId).NotEmpty();
    }
}

/// <summary>
/// Borrado físico de la fila. El objeto del bucket lo recoge OrphanedFileCleanupInterceptor, que
/// ve la entidad como Deleted en este mismo save y encola su clave en el outbox — mismo criterio
/// que DeleteTourImage.
/// </summary>
public sealed class DeletePassengerDocumentCommandHandler(
    IUnitOfWork uow,
    IValidator<DeletePassengerDocumentCommand> validator,
    IPassengerDocumentRepository documents
) : CommandHandler<DeletePassengerDocumentCommand>(uow, validator)
{
    protected override async Task Execute(
        DeletePassengerDocumentCommand request,
        CancellationToken ct
    )
    {
        var entity = await documents.FindByIdAsync(request.DocumentId, ct);
        if (entity is null || entity.PassengerId != request.PassengerId)
            throw new NotFoundException(
                $"Documento con Id '{request.DocumentId}' no encontrado para el pasajero '{request.PassengerId}'."
            );

        documents.Remove(entity);
    }
}
