using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record DeactivateVariantAttributeValueCommand(Guid ValueId) : IRequest;

public sealed class DeactivateVariantAttributeValueCommandValidator
    : AbstractValidator<DeactivateVariantAttributeValueCommand>
{
    public DeactivateVariantAttributeValueCommandValidator()
    {
        RuleFor(x => x.ValueId).NotEmpty();
    }
}

public sealed class DeactivateVariantAttributeValueCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateVariantAttributeValueCommand> validator,
    IVariantAttributeValueRepository values
) : CommandHandler<DeactivateVariantAttributeValueCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateVariantAttributeValueCommand request,
        CancellationToken ct
    )
    {
        var entity = await values.FindByIdAsync(request.ValueId, ct);
        if (entity is null)
            throw new NotFoundException($"Valor con Id '{request.ValueId}' no encontrado.");

        entity.Deactivate();
    }
}
