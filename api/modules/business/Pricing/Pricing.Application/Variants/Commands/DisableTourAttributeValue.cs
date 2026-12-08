using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record DisableTourAttributeValueCommand(Guid TourAttributeValueId) : IRequest;

public sealed class DisableTourAttributeValueCommandValidator
    : AbstractValidator<DisableTourAttributeValueCommand>
{
    public DisableTourAttributeValueCommandValidator()
    {
        RuleFor(x => x.TourAttributeValueId).NotEmpty();
    }
}

public sealed class DisableTourAttributeValueCommandHandler(
    IUnitOfWork uow,
    IValidator<DisableTourAttributeValueCommand> validator,
    ITourAttributeValueRepository tourValues
) : CommandHandler<DisableTourAttributeValueCommand>(uow, validator)
{
    protected override async Task Execute(
        DisableTourAttributeValueCommand request,
        CancellationToken ct
    )
    {
        var entity = await tourValues.FindByIdAsync(request.TourAttributeValueId, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Valor de tour con Id '{request.TourAttributeValueId}' no encontrado."
            );

        entity.Deactivate();
    }
}
