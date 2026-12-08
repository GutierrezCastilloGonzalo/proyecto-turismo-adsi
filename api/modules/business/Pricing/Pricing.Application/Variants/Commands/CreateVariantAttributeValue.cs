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

public sealed record CreateVariantAttributeValueCommand(Guid AttributeId, string Code, string Name)
    : IRequest<VariantAttributeValueResponse>;

public sealed class CreateVariantAttributeValueCommandValidator
    : AbstractValidator<CreateVariantAttributeValueCommand>
{
    public CreateVariantAttributeValueCommandValidator()
    {
        RuleFor(x => x.AttributeId).NotEmpty();
        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("El código del valor es obligatorio.")
            .MaximumLength(50);
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("El nombre visible es obligatorio.")
            .MaximumLength(2000);
    }
}

public sealed class CreateVariantAttributeValueCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateVariantAttributeValueCommand> validator,
    IVariantAttributeRepository attributes,
    IVariantAttributeValueRepository values,
    IEntityTranslationSync translationSync
)
    : CommandHandler<CreateVariantAttributeValueCommand, VariantAttributeValueResponse>(
        uow,
        validator
    )
{
    protected override async Task<VariantAttributeValueResponse> Execute(
        CreateVariantAttributeValueCommand request,
        CancellationToken ct
    )
    {
        var attribute = await attributes.FindByIdAsync(request.AttributeId, ct);
        if (attribute is null)
            throw new NotFoundException($"Atributo con Id '{request.AttributeId}' no encontrado.");

        var duplicate = await values.GetByCodeAsync(attribute.Id, request.Code, ct);
        if (duplicate is not null)
            throw new ConflictException(
                $"El atributo '{attribute.Code}' ya tiene un valor activo '{request.Code}'."
            );

        var entity = new VariantAttributeValue(attribute.Id, request.Code);
        values.Add(entity);

        await translationSync.UpsertAdminLocaleAsync(
            PricingEntityTypes.VariantAttributeValue,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse(request.Name.Trim());
    }
}
