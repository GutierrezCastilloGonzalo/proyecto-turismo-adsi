using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record DeactivateVariantAttributeCommand(Guid AttributeId) : IRequest;

public sealed class DeactivateVariantAttributeCommandValidator
    : AbstractValidator<DeactivateVariantAttributeCommand>
{
    public DeactivateVariantAttributeCommandValidator()
    {
        RuleFor(x => x.AttributeId).NotEmpty();
    }
}

public sealed class DeactivateVariantAttributeCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateVariantAttributeCommand> validator,
    IVariantAttributeRepository attributes
) : CommandHandler<DeactivateVariantAttributeCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateVariantAttributeCommand request,
        CancellationToken ct
    )
    {
        var entity = await attributes.FindByIdAsync(request.AttributeId, ct);
        if (entity is null)
            throw new NotFoundException($"Atributo con Id '{request.AttributeId}' no encontrado.");

        entity.Deactivate();
    }
}
