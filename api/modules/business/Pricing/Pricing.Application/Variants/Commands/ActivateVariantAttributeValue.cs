using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record ActivateVariantAttributeValueCommand(Guid ValueId) : IRequest;

public sealed class ActivateVariantAttributeValueCommandValidator
    : AbstractValidator<ActivateVariantAttributeValueCommand>
{
    public ActivateVariantAttributeValueCommandValidator()
    {
        RuleFor(x => x.ValueId).NotEmpty();
    }
}

public sealed class ActivateVariantAttributeValueCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateVariantAttributeValueCommand> validator,
    IVariantAttributeValueRepository values
) : CommandHandler<ActivateVariantAttributeValueCommand>(uow, validator)
{
    protected override async Task Execute(
        ActivateVariantAttributeValueCommand request,
        CancellationToken ct
    )
    {
        var entity = await values.FindByIdUnfilteredAsync(request.ValueId, ct);
        if (entity is null)
            throw new NotFoundException($"Valor con Id '{request.ValueId}' no encontrado.");

        var duplicate = await values.GetByCodeAsync(entity.VariantAttributeId, entity.Code, ct);
        if (duplicate is not null && duplicate.Id != entity.Id)
            throw new ConflictException(
                $"No se puede reactivar: ese atributo ya tiene un valor activo '{entity.Code}'."
            );

        entity.Activate();
    }
}
