using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;

namespace Pricing.Application.Variants.Queries;

/// <summary>IsActive null devuelve también los archivados: el admin los filtra por estado.</summary>
public sealed record ListVariantAttributesQuery(bool? IsActive = null)
    : IRequest<IReadOnlyList<VariantAttributeResponse>>;

public sealed class ListVariantAttributesQueryHandler(
    IVariantAttributeRepository attributes,
    ISender sender
) : IRequestHandler<ListVariantAttributesQuery, IReadOnlyList<VariantAttributeResponse>>
{
    public async Task<IReadOnlyList<VariantAttributeResponse>> Handle(
        ListVariantAttributesQuery request,
        CancellationToken ct
    )
    {
        var items = await attributes.ListAsync(request.IsActive, ct);
        if (items.Count == 0)
            return [];

        var names = await VariantTranslationComposer.LoadAttributeNamesAsync(
            sender,
            [.. items.Select(x => x.Id)],
            ct
        );

        return [.. items.Select(x => x.ToResponse(names.NameOrNull(x.Id)))];
    }
}
