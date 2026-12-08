using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record ActivateVariantAttributeCommand(Guid AttributeId) : IRequest;

public sealed class ActivateVariantAttributeCommandValidator
    : AbstractValidator<ActivateVariantAttributeCommand>
{
    public ActivateVariantAttributeCommandValidator()
    {
        RuleFor(x => x.AttributeId).NotEmpty();
    }
}

public sealed class ActivateVariantAttributeCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateVariantAttributeCommand> validator,
    IVariantAttributeRepository attributes
) : CommandHandler<ActivateVariantAttributeCommand>(uow, validator)
{
    protected override async Task Execute(
        ActivateVariantAttributeCommand request,
        CancellationToken ct
    )
    {
        var entity = await attributes.FindByIdUnfilteredAsync(request.AttributeId, ct);
        if (entity is null)
            throw new NotFoundException($"Atributo con Id '{request.AttributeId}' no encontrado.");

        var duplicate = await attributes.GetByCodeAsync(entity.Code, ct);
        if (duplicate is not null && duplicate.Id != entity.Id)
            throw new ConflictException(
                $"No se puede reactivar: ya hay un atributo activo con el código '{entity.Code}'."
            );

        entity.Activate();
    }
}
