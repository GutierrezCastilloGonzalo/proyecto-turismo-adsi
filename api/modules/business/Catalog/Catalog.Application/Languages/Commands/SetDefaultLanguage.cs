using Catalog.Application.Languages.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Commands;

public sealed record SetDefaultLanguageCommand(Guid Id) : IRequest<LanguageResponse>;

public sealed class SetDefaultLanguageCommandValidator
    : AbstractValidator<SetDefaultLanguageCommand>
{
    public SetDefaultLanguageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class SetDefaultLanguageCommandHandler(
    IUnitOfWork uow,
    IValidator<SetDefaultLanguageCommand> validator,
    ILanguageRepository languages
) : CommandHandler<SetDefaultLanguageCommand, LanguageResponse>(uow, validator)
{
    protected override async Task<LanguageResponse> Execute(
        SetDefaultLanguageCommand request,
        CancellationToken ct
    )
    {
        var target = await languages.FindByIdUnfilteredAsync(request.Id, ct);
        if (target is null)
            throw new NotFoundException($"Idioma con Id '{request.Id}' no encontrado.");

        // Se valida ANTES de tocar el default actual: si no, dejaríamos el estado a medias
        // antes de lanzar. La misma guarda vive en MarkAsDefault como red de seguridad.
        DomainException.ThrowIf(
            !target.IsActive,
            "Un idioma archivado no puede ser el idioma por defecto."
        );

        // Idempotente: pedir el default sobre el que ya lo es no cambia nada.
        if (target.IsDefault)
            return target.ToResponse();

        var current = await languages.GetDefaultAsync(ct);
        if (current is not null)
        {
            current.ClearDefault();

            // Flush intermedio, no commit: sigue dentro de la transacción que abrió Handle y se
            // revierte entera si algo falla. Es obligatorio porque el índice parcial único de
            // IsDefault se evalúa por sentencia, y EF ordena los UPDATE de un batch por orden de
            // rastreo de las entidades, no por orden de mutación: el target se carga primero, así
            // que tomaría la marca antes de que el default anterior la suelte y Postgres
            // devolvería un 23505 crudo.
            await Uow.SaveChangesAsync(ct);
        }

        target.MarkAsDefault();
        return target.ToResponse();
    }
}
