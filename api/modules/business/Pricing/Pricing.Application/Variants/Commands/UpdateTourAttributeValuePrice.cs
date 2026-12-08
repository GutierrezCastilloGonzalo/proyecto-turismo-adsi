using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record UpdateTourAttributeValuePriceCommand(
    Guid TourAttributeValueId,
    decimal PriceExtra
) : IRequest<TourAttributeValueResponse>;

public sealed class UpdateTourAttributeValuePriceCommandValidator
    : AbstractValidator<UpdateTourAttributeValuePriceCommand>
{
    public UpdateTourAttributeValuePriceCommandValidator()
    {
        RuleFor(x => x.TourAttributeValueId).NotEmpty();
    }
}

public sealed class UpdateTourAttributeValuePriceCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateTourAttributeValuePriceCommand> validator,
    ITourAttributeValueRepository tourValues
) : CommandHandler<UpdateTourAttributeValuePriceCommand, TourAttributeValueResponse>(uow, validator)
{
    protected override async Task<TourAttributeValueResponse> Execute(
        UpdateTourAttributeValuePriceCommand request,
        CancellationToken ct
    )
    {
        var entity = await tourValues.FindByIdAsync(request.TourAttributeValueId, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Valor de tour con Id '{request.TourAttributeValueId}' no encontrado."
            );

        entity.UpdatePriceExtra(request.PriceExtra);
        return entity.ToResponse();
    }
}
