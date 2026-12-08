using Catalog.Application.Currencies.Dtos;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Currencies.Commands;

public sealed record CreateCurrencyCommand(string Code, string Name, string Symbol)
    : IRequest<CurrencyResponse>;

public sealed class CreateCurrencyCommandValidator : AbstractValidator<CreateCurrencyCommand>
{
    public CreateCurrencyCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .Length(3)
            .Matches("^[A-Za-z]{3}$")
            .WithMessage("El código debe ser ISO 4217 de 3 letras.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Symbol).NotEmpty().MaximumLength(5);
    }
}

public sealed class CreateCurrencyCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateCurrencyCommand> validator,
    ICurrencyRepository currencies,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateCurrencyCommand, CurrencyResponse>(uow, validator)
{
    protected override async Task<CurrencyResponse> Execute(
        CreateCurrencyCommand request,
        CancellationToken ct
    )
    {
        var code = Currency.NormalizeCode(request.Code);
        if (await currencies.ExistsByCodeAsync(code, ct))
            throw new ConflictException($"Ya existe una moneda con el código '{code}'.");

        // Alta manual sin fuente ISO: OfficialName arranca igual al nombre que tipeó el admin —
        // no hay otro dato oficial disponible todavía. El nombre editable va a i18n.
        var entity = new Currency(code, request.Name, request.Symbol);
        currencies.Add(entity);

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Currency,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
