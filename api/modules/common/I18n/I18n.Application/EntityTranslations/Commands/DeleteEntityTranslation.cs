using FluentValidation;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace I18n.Application.EntityTranslations;

public record DeleteEntityTranslationCommand(Guid Id) : IRequest;

public class DeleteEntityTranslationHandler(
    IEntityTranslationRepository repo,
    IUnitOfWork uow,
    IValidator<DeleteEntityTranslationCommand> validator
) : CommandHandler<DeleteEntityTranslationCommand>(uow, validator)
{
    protected override async Task Execute(
        DeleteEntityTranslationCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await repo.FindByIdUnfilteredAsync(request.Id, ct)
            ?? throw NotFoundException.For<EntityTranslation>(request.Id);

        repo.Remove(entity);
    }
}

public class DeleteEntityTranslationCommandValidator
    : AbstractValidator<DeleteEntityTranslationCommand>
{
    public DeleteEntityTranslationCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}
