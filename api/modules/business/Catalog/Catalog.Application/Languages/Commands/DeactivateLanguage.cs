using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Commands;

public sealed record DeactivateLanguageCommand(Guid Id) : IRequest;

public sealed class DeactivateLanguageCommandValidator
    : AbstractValidator<DeactivateLanguageCommand>
{
    public DeactivateLanguageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateLanguageCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateLanguageCommand> validator,
    ILanguageRepository languages
) : CommandHandler<DeactivateLanguageCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateLanguageCommand request, CancellationToken ct)
    {
        var entity = await languages.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Idioma con Id '{request.Id}' no encontrado.");

        // Lanza DomainException (422) si es el idioma por defecto.
        entity.Deactivate();
    }
}
