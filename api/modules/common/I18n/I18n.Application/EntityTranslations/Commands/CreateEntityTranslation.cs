using FluentValidation;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;
using MediatR;
using RichContent;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace I18n.Application.EntityTranslations;

public record CreateEntityTranslationCommand(
    string EntityType,
    Guid EntityId,
    string Locale,
    string Field,
    string Value
) : IRequest<Guid>;

public class CreateEntityTranslationHandler(
    IEntityTranslationRepository repo,
    IUnitOfWork uow,
    IValidator<CreateEntityTranslationCommand> validator
) : CommandHandler<CreateEntityTranslationCommand, Guid>(uow, validator)
{
    protected override async Task<Guid> Execute(
        CreateEntityTranslationCommand request,
        CancellationToken ct
    )
    {
        var existing = await repo.FindAsync(
            request.EntityType,
            request.EntityId,
            request.Locale,
            request.Field,
            ct
        );

        if (existing is not null)
            throw new DomainException(
                "Ya existe una traducción para este tipo, entidad, locale y campo.",
                title: "Traducción duplicada"
            );

        var def = TranslatableRegistry.Require(request.EntityType);
        var fieldKey = TranslatableRegistry.CanonicalField(def.EntityType, request.Field)!;
        var localeKey = TranslatableRegistry.CanonicalLocale(request.Locale)!;

        var entity = new EntityTranslation(
            def.EntityType,
            request.EntityId,
            localeKey,
            fieldKey,
            NormalizeValue(def, fieldKey, request.Value)
        );

        repo.Add(entity);
        return entity.Id;
    }

    private static string NormalizeValue(
        TranslatableEntityDefinition definition,
        string field,
        string value
    ) =>
        definition.Fields.First(f => f.Field == field).Input == TranslatableFieldInput.RichText
            ? RichContentSanitizer.Sanitize(value).Html
            : value;
}

public class CreateEntityTranslationCommandValidator
    : AbstractValidator<CreateEntityTranslationCommand>
{
    public CreateEntityTranslationCommandValidator()
    {
        RuleFor(x => x.EntityType)
            .NotEmpty()
            .MaximumLength(64)
            .Must(TranslatableRegistry.IsTranslatable)
            .WithMessage("El tipo de entidad no es traducible.");

        RuleFor(x => x.EntityId).NotEmpty();

        RuleFor(x => x.Locale)
            .NotEmpty()
            .MaximumLength(5)
            .Must(TranslatableRegistry.IsLandingLocale)
            .WithMessage(
                "Solo se permiten locales de landing (p. ej. en). El español se edita desde la ficha de la entidad."
            );

        RuleFor(x => x.Field)
            .NotEmpty()
            .MaximumLength(64)
            .Must((cmd, field) => TranslatableRegistry.IsAllowedField(cmd.EntityType, field))
            .WithMessage("El campo no está tipado para este tipo de entidad.");

        RuleFor(x => x.Value).NotEmpty().MaximumLength(10000);
    }
}
