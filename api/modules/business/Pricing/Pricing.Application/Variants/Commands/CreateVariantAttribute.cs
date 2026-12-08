using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.I18n;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record CreateVariantAttributeCommand(string Code, string Name)
    : IRequest<VariantAttributeResponse>;

public sealed class CreateVariantAttributeCommandValidator
    : AbstractValidator<CreateVariantAttributeCommand>
{
    public CreateVariantAttributeCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("El código del atributo es obligatorio.")
            .MaximumLength(50);
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("El nombre visible es obligatorio.")
            .MaximumLength(2000);
    }
}

public sealed class CreateVariantAttributeCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateVariantAttributeCommand> validator,
    IVariantAttributeRepository attributes,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateVariantAttributeCommand, VariantAttributeResponse>(uow, validator)
{
    protected override async Task<VariantAttributeResponse> Execute(
        CreateVariantAttributeCommand request,
        CancellationToken ct
    )
    {
        var duplicate = await attributes.GetByCodeAsync(request.Code, ct);
        if (duplicate is not null)
            throw new ConflictException(
                $"Ya existe un atributo activo con el código '{request.Code}'."
            );

        var entity = new VariantAttribute(request.Code);
        attributes.Add(entity);

        await translationSync.UpsertAdminLocaleAsync(
            PricingEntityTypes.VariantAttribute,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse(request.Name.Trim());
    }
}
