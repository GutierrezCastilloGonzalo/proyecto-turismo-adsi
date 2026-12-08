using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Queries;

public sealed record ListVariantAttributeValuesQuery(Guid AttributeId)
    : IRequest<IReadOnlyList<VariantAttributeValueResponse>>;

public sealed class ListVariantAttributeValuesQueryHandler(
    IVariantAttributeRepository attributes,
    IVariantAttributeValueRepository values,
    ISender sender
) : IRequestHandler<ListVariantAttributeValuesQuery, IReadOnlyList<VariantAttributeValueResponse>>
{
    public async Task<IReadOnlyList<VariantAttributeValueResponse>> Handle(
        ListVariantAttributeValuesQuery request,
        CancellationToken ct
    )
    {
        var attribute = await attributes.FindByIdUnfilteredAsync(request.AttributeId, ct);
        if (attribute is null)
            throw new NotFoundException($"Atributo con Id '{request.AttributeId}' no encontrado.");

        var items = await values.ListByAttributeAsync(attribute.Id, ct);
        if (items.Count == 0)
            return [];

        var names = await VariantTranslationComposer.LoadValueNamesAsync(
            sender,
            [.. items.Select(x => x.Id)],
            ct
        );

        return [.. items.Select(x => x.ToResponse(names.NameOrNull(x.Id)))];
    }
}
