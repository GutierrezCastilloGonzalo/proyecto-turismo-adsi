using Catalog.Application.Currencies.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Currencies.Commands;

public sealed record UpdateCurrencyCommand(Guid Id, string Name, string Symbol)
    : IRequest<CurrencyResponse>;

public sealed class UpdateCurrencyCommandValidator : AbstractValidator<UpdateCurrencyCommand>
{
    public UpdateCurrencyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Symbol).NotEmpty().MaximumLength(5);
    }
}

public sealed class UpdateCurrencyCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateCurrencyCommand> validator,
    ICurrencyRepository currencies,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateCurrencyCommand, CurrencyResponse>(uow, validator)
{
    protected override async Task<CurrencyResponse> Execute(
        UpdateCurrencyCommand request,
        CancellationToken ct
    )
    {
        var entity = await currencies.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Moneda con Id '{request.Id}' no encontrada.");

        entity.Update(request.Symbol);

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Currency,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
