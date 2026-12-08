using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.I18n;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record UpdateVariantAttributeValueCommand(Guid ValueId, string Code, string Name)
    : IRequest<VariantAttributeValueResponse>;

public sealed class UpdateVariantAttributeValueCommandValidator
    : AbstractValidator<UpdateVariantAttributeValueCommand>
{
    public UpdateVariantAttributeValueCommandValidator()
    {
        RuleFor(x => x.ValueId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateVariantAttributeValueCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateVariantAttributeValueCommand> validator,
    IVariantAttributeValueRepository values,
    IEntityTranslationSync translationSync
)
    : CommandHandler<UpdateVariantAttributeValueCommand, VariantAttributeValueResponse>(
        uow,
        validator
    )
{
    protected override async Task<VariantAttributeValueResponse> Execute(
        UpdateVariantAttributeValueCommand request,
        CancellationToken ct
    )
    {
        var entity = await values.FindByIdAsync(request.ValueId, ct);
        if (entity is null)
            throw new NotFoundException($"Valor con Id '{request.ValueId}' no encontrado.");

        var duplicate = await values.GetByCodeAsync(entity.VariantAttributeId, request.Code, ct);
        if (duplicate is not null && duplicate.Id != entity.Id)
            throw new ConflictException(
                $"Ese atributo ya tiene un valor activo con el código '{request.Code}'."
            );

        entity.Update(request.Code);

        await translationSync.UpsertAdminLocaleAsync(
            PricingEntityTypes.VariantAttributeValue,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse(request.Name.Trim());
    }
}
