using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Currencies.Commands;

public sealed record DeleteCurrencyCommand(Guid Id) : IRequest;

public sealed class DeleteCurrencyCommandValidator : AbstractValidator<DeleteCurrencyCommand>
{
    public DeleteCurrencyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteCurrencyCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteCurrencyCommand> validator,
    ICurrencyRepository currencies,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteCurrencyCommand>(uow, validator)
{
    protected override async Task Execute(DeleteCurrencyCommand request, CancellationToken ct)
    {
        var entity = await currencies.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Moneda con Id '{request.Id}' no encontrada.");

        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.Currency, entity.Id, ct);
        currencies.Remove(entity);
    }
}
