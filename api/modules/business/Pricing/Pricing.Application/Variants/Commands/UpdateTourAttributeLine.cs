using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Enums;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record UpdateTourAttributeLineCommand(Guid LineId, string CreationMode, int SortOrder)
    : IRequest<TourAttributeLineResponse>;

public sealed class UpdateTourAttributeLineCommandValidator
    : AbstractValidator<UpdateTourAttributeLineCommand>
{
    public UpdateTourAttributeLineCommandValidator()
    {
        RuleFor(x => x.LineId).NotEmpty();
        RuleFor(x => x.CreationMode)
            .Must(x => Enum.TryParse<VariantCreationMode>(x, ignoreCase: true, out _))
            .WithMessage(
                $"El modo debe ser uno de: {string.Join(", ", Enum.GetNames<VariantCreationMode>())}."
            );
    }
}

public sealed class UpdateTourAttributeLineCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateTourAttributeLineCommand> validator,
    ITourAttributeLineRepository lines,
    IVariantAttributeRepository attributes,
    ITourAttributeValueRepository values,
    ISender sender
) : CommandHandler<UpdateTourAttributeLineCommand, TourAttributeLineResponse>(uow, validator)
{
    protected override async Task<TourAttributeLineResponse> Execute(
        UpdateTourAttributeLineCommand request,
        CancellationToken ct
    )
    {
        var entity = await lines.FindByIdAsync(request.LineId, ct);
        if (entity is null)
            throw new NotFoundException($"Línea con Id '{request.LineId}' no encontrada.");

        var attribute = await attributes.FindByIdUnfilteredAsync(entity.VariantAttributeId, ct);
        var mode = Enum.Parse<VariantCreationMode>(request.CreationMode, ignoreCase: true);
        entity.Update(mode, request.SortOrder);

        var lineValues = await values.ListByLineAsync(entity.Id, ct);

        var attributeNames = await VariantTranslationComposer.LoadAttributeNamesAsync(
            sender,
            [entity.VariantAttributeId],
            ct
        );
        var valueNames = await VariantTranslationComposer.LoadValueNamesAsync(
            sender,
            [.. lineValues.Select(x => x.VariantAttributeValueId)],
            ct
        );

        return entity.ToResponse(
            attribute?.Code ?? string.Empty,
            attributeNames.NameOrNull(entity.VariantAttributeId),
            [
                .. lineValues.Select(x =>
                    x.ToResponse(valueNames.NameOrNull(x.VariantAttributeValueId))
                ),
            ]
        );
    }
}
