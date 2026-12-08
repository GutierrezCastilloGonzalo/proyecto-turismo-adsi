using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Sales.Application.Bookings.Queries;

/// <summary>
/// Listado paginado sin líneas embebidas (Items siempre []): la tabla no las necesita, solo la
/// ficha (GetBookingByIdQuery sí las trae) — evita un N+1 de BookingItems por fila.
/// </summary>
public sealed class GetBookingsQuery : PagedRequest, IRequest<PagedResponse<BookingResponse>>
{
    public string? Status { get; init; }
}

public sealed class GetBookingsQueryValidator : AbstractValidator<GetBookingsQuery>
{
    public GetBookingsQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => Booking.AllowedStatuses.Contains(status))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage(
                $"El estado no es válido. Valores permitidos: {string.Join(", ", Booking.AllowedStatuses)}."
            );
    }
}

public sealed class GetBookingsQueryHandler(
    IBookingRepository bookings,
    IValidator<GetBookingsQuery> validator
) : IRequestHandler<GetBookingsQuery, PagedResponse<BookingResponse>>
{
    public async Task<PagedResponse<BookingResponse>> Handle(
        GetBookingsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var paged = await bookings.FindManyPagedAsync(
            request,
            x => x,
            query =>
                string.IsNullOrWhiteSpace(request.Status)
                    ? query
                    : query.Where(x => x.Status == request.Status),
            ct
        );

        if (paged.Items.Count == 0)
            return new PagedResponse<BookingResponse>([], paged.Total, paged.Page, paged.PageSize);

        var responses = paged
            .Items.Select(x =>
                x.ToResponse(
                    [],
                    x.Customer?.Person?.DisplayName,
                    x.Seller?.Person?.DisplayName,
                    x.Language?.Name ?? string.Empty
                )
            )
            .ToList();

        return new PagedResponse<BookingResponse>(
            responses,
            paged.Total,
            paged.Page,
            paged.PageSize
        );
    }
}
