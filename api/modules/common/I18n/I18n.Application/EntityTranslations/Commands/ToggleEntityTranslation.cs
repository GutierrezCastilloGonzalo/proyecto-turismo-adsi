using FluentValidation;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace I18n.Application.EntityTranslations;

public record ToggleEntityTranslationCommand(Guid Id, bool IsActive) : IRequest;

public class ToggleEntityTranslationHandler(
    IEntityTranslationRepository repo,
    IUnitOfWork uow,
    IValidator<ToggleEntityTranslationCommand> validator
) : CommandHandler<ToggleEntityTranslationCommand>(uow, validator)
{
    protected override async Task Execute(
        ToggleEntityTranslationCommand request,
        CancellationToken ct
    )
    {
        // Unfiltered: una traducción archivada queda fuera del query filter y hay que poder reactivarla.
        var entity =
            await repo.FindByIdUnfilteredAsync(request.Id, ct)
            ?? throw NotFoundException.For<EntityTranslation>(request.Id);

        if (request.IsActive)
            entity.Restore();
        else
            entity.SoftDelete();
    }
}

public class ToggleEntityTranslationCommandValidator
    : AbstractValidator<ToggleEntityTranslationCommand>
{
    public ToggleEntityTranslationCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}
