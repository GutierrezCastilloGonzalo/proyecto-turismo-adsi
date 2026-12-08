using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Commands;

public sealed record ActivateLanguageCommand(Guid Id) : IRequest;

public sealed class ActivateLanguageCommandValidator : AbstractValidator<ActivateLanguageCommand>
{
    public ActivateLanguageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateLanguageCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateLanguageCommand> validator,
    ILanguageRepository languages
) : CommandHandler<ActivateLanguageCommand>(uow, validator)
{
    protected override async Task Execute(ActivateLanguageCommand request, CancellationToken ct)
    {
        var entity = await languages.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Idioma con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
