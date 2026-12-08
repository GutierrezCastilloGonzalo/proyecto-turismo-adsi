using Catalog.Application.Languages.Dtos;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Commands;

public sealed record CreateLanguageCommand(string Code, string Name) : IRequest<LanguageResponse>;

public sealed class CreateLanguageCommandValidator : AbstractValidator<CreateLanguageCommand>
{
    public CreateLanguageCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(5)
            .Matches("^[A-Za-z]{2}(-[A-Za-z]{2})?$")
            .WithMessage("El código debe ser ISO 639-1 / BCP 47, como 'es', 'en' o 'pt-BR'.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
    }
}

public sealed class CreateLanguageCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateLanguageCommand> validator,
    ILanguageRepository languages
) : CommandHandler<CreateLanguageCommand, LanguageResponse>(uow, validator)
{
    protected override async Task<LanguageResponse> Execute(
        CreateLanguageCommand request,
        CancellationToken ct
    )
    {
        var code = Language.NormalizeCode(request.Code);
        if (await languages.ExistsByCodeAsync(code, ct))
            throw new ConflictException($"Ya existe un idioma con el código '{code}'.");

        // Nace sin la marca de default: sólo la mueve SetDefaultLanguageCommand.
        var entity = new Language(code, request.Name);
        languages.Add(entity);
        return entity.ToResponse();
    }
}
