using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Commands;

public sealed record DeleteLanguageCommand(Guid Id) : IRequest;

public sealed class DeleteLanguageCommandValidator : AbstractValidator<DeleteLanguageCommand>
{
    public DeleteLanguageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteLanguageCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteLanguageCommand> validator,
    ILanguageRepository languages
) : CommandHandler<DeleteLanguageCommand>(uow, validator)
{
    protected override async Task Execute(DeleteLanguageCommand request, CancellationToken ct)
    {
        var entity = await languages.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Idioma con Id '{request.Id}' no encontrado.");

        // La guarda vive acá y no en la entidad: repo.Remove no pasa por el dominio.
        DomainException.ThrowIf(entity.IsDefault, "El idioma por defecto no se puede eliminar.");

        languages.Remove(entity);
    }
}
