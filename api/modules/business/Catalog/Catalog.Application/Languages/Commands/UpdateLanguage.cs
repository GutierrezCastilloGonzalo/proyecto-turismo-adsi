using Catalog.Application.Languages.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Commands;

public sealed record UpdateLanguageCommand(Guid Id, string Name) : IRequest<LanguageResponse>;

public sealed class UpdateLanguageCommandValidator : AbstractValidator<UpdateLanguageCommand>
{
    public UpdateLanguageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
    }
}

public sealed class UpdateLanguageCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateLanguageCommand> validator,
    ILanguageRepository languages
) : CommandHandler<UpdateLanguageCommand, LanguageResponse>(uow, validator)
{
    protected override async Task<LanguageResponse> Execute(
        UpdateLanguageCommand request,
        CancellationToken ct
    )
    {
        var entity = await languages.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Idioma con Id '{request.Id}' no encontrado.");

        // El código es clave de negocio: no se edita.
        entity.Update(request.Name);
        return entity.ToResponse();
    }
}
