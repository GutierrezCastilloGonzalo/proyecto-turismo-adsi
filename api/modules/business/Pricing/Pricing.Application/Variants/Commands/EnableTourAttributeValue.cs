using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Habilita un valor del catálogo global para un tour concreto y le fija el extra por pasajero.
/// </summary>
public sealed record EnableTourAttributeValueCommand(
    Guid LineId,
    Guid VariantAttributeValueId,
    decimal PriceExtra
) : IRequest<TourAttributeValueResponse>;

public sealed class EnableTourAttributeValueCommandValidator
    : AbstractValidator<EnableTourAttributeValueCommand>
{
    public EnableTourAttributeValueCommandValidator()
    {
        RuleFor(x => x.LineId).NotEmpty();
        RuleFor(x => x.VariantAttributeValueId).NotEmpty();
    }
}

public sealed class EnableTourAttributeValueCommandHandler(
    IUnitOfWork uow,
    IValidator<EnableTourAttributeValueCommand> validator,
    ITourAttributeLineRepository lines,
    IVariantAttributeValueRepository catalogValues,
    ITourAttributeValueRepository tourValues
) : CommandHandler<EnableTourAttributeValueCommand, TourAttributeValueResponse>(uow, validator)
{
    protected override async Task<TourAttributeValueResponse> Execute(
        EnableTourAttributeValueCommand request,
        CancellationToken ct
    )
    {
        var line = await lines.FindByIdAsync(request.LineId, ct);
        if (line is null)
            throw new NotFoundException($"Línea con Id '{request.LineId}' no encontrada.");

        var value = await catalogValues.FindByIdAsync(request.VariantAttributeValueId, ct);
        if (value is null)
            throw new NotFoundException(
                $"Valor con Id '{request.VariantAttributeValueId}' no encontrado."
            );

        // El valor tiene que ser del mismo eje que declara la línea; si no, el tour terminaría
        // ofreciendo "Doble" como si fuera una modalidad de servicio.
        if (value.VariantAttributeId != line.VariantAttributeId)
            throw new ConflictException(
                "El valor pertenece a otro atributo distinto al de esta línea."
            );

        var existing = await tourValues.ListByLineAsync(line.Id, ct);
        if (existing.Any(x => x.IsActive && x.VariantAttributeValueId == value.Id))
            throw new ConflictException($"El valor '{value.Code}' ya está habilitado en el tour.");

        var entity = new TourAttributeValue(line.Id, value.Id, request.PriceExtra);
        tourValues.Add(entity);
        return entity.ToResponse(value.Code);
    }
}
