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

public sealed record UpdateVariantAttributeCommand(Guid AttributeId, string Code, string Name)
    : IRequest<VariantAttributeResponse>;

public sealed class UpdateVariantAttributeCommandValidator
    : AbstractValidator<UpdateVariantAttributeCommand>
{
    public UpdateVariantAttributeCommandValidator()
    {
        RuleFor(x => x.AttributeId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateVariantAttributeCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateVariantAttributeCommand> validator,
    IVariantAttributeRepository attributes,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateVariantAttributeCommand, VariantAttributeResponse>(uow, validator)
{
    protected override async Task<VariantAttributeResponse> Execute(
        UpdateVariantAttributeCommand request,
        CancellationToken ct
    )
    {
        var entity = await attributes.FindByIdAsync(request.AttributeId, ct);
        if (entity is null)
            throw new NotFoundException($"Atributo con Id '{request.AttributeId}' no encontrado.");

        var duplicate = await attributes.GetByCodeAsync(request.Code, ct);
        if (duplicate is not null && duplicate.Id != entity.Id)
            throw new ConflictException(
                $"Ya existe un atributo activo con el código '{request.Code}'."
            );

        entity.Update(request.Code);

        await translationSync.UpsertAdminLocaleAsync(
            PricingEntityTypes.VariantAttribute,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse(request.Name.Trim());
    }
}
