using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Exceptions;
using Suppliers.Application.ItineraryCosts.Dtos;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.ItineraryCosts.Queries;

public sealed record GetItineraryCostsByItineraryQuery(Guid ItineraryId)
    : IRequest<IReadOnlyList<ItineraryCostResponse>>;

public sealed class GetItineraryCostsByItineraryQueryValidator
    : AbstractValidator<GetItineraryCostsByItineraryQuery>
{
    public GetItineraryCostsByItineraryQueryValidator()
    {
        RuleFor(x => x.ItineraryId).NotEmpty();
    }
}

public sealed class GetItineraryCostsByItineraryQueryHandler(
    IItineraryCostRepository itineraryCosts,
    IItineraryRepository itineraries,
    ISender sender,
    IValidator<GetItineraryCostsByItineraryQuery> validator
) : IRequestHandler<GetItineraryCostsByItineraryQuery, IReadOnlyList<ItineraryCostResponse>>
{
    public async Task<IReadOnlyList<ItineraryCostResponse>> Handle(
        GetItineraryCostsByItineraryQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var itinerary = await itineraries.FindByIdUnfilteredAsync(request.ItineraryId, ct);
        if (itinerary is null)
            throw new NotFoundException(
                $"Itinerario con Id '{request.ItineraryId}' no encontrado."
            );

        var rows = await itineraryCosts.ListByItineraryIdAsync(request.ItineraryId, ct);
        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            rows.Select(x => x.ServiceId).ToList(),
            ct
        );

        return rows.Select(x =>
                x.ToResponse().WithServiceName(names.GetValueOrDefault(x.ServiceId))
            )
            .ToList();
    }
}
