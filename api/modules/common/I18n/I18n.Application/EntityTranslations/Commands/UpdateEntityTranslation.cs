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

public record UpdateEntityTranslationCommand(Guid Id, string Value) : IRequest;

public class UpdateEntityTranslationHandler(
    IEntityTranslationRepository repo,
    IUnitOfWork uow,
    IValidator<UpdateEntityTranslationCommand> validator
) : CommandHandler<UpdateEntityTranslationCommand>(uow, validator)
{
    protected override async Task Execute(
        UpdateEntityTranslationCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await repo.FindByIdAsync(request.Id, ct)
            ?? throw NotFoundException.For<EntityTranslation>(request.Id);

        var definition = TranslatableRegistry.Get(entity.EntityType);
        var value =
            definition?.Fields.FirstOrDefault(f => f.Field == entity.Field)?.Input
            == TranslatableFieldInput.RichText
                ? RichContentSanitizer.Sanitize(request.Value).Html
                : request.Value;
        entity.UpdateValue(value);
    }
}

public class UpdateEntityTranslationCommandValidator
    : AbstractValidator<UpdateEntityTranslationCommand>
{
    public UpdateEntityTranslationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Value).NotEmpty().MaximumLength(10000);
    }
}
