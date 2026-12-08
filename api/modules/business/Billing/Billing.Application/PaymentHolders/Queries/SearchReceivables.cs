using Billing.Application.Dtos;
using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Billing.Application.PaymentHolders.Queries;

/// <summary>
/// Cuentas por cobrar: qué reservas deben plata y cuánta. Responde la pregunta que hoy obligaba a
/// recorrer reserva por reserva.
/// </summary>
public sealed class SearchReceivablesQuery
    : PagedRequest,
        IRequest<PagedResponse<ReceivableResponse>>
{
    /// <summary>Por defecto sólo lo que falta cobrar; en false lista todas para conciliar.</summary>
    public bool OnlyWithBalance { get; init; } = true;
}

public sealed class SearchReceivablesQueryValidator : AbstractValidator<SearchReceivablesQuery>
{
    public SearchReceivablesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class SearchReceivablesQueryHandler(
    IPaymentHolderRepository holders,
    IValidator<SearchReceivablesQuery> validator
) : IRequestHandler<SearchReceivablesQuery, PagedResponse<ReceivableResponse>>
{
    public async Task<PagedResponse<ReceivableResponse>> Handle(
        SearchReceivablesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (items, total) = await holders.SearchReceivablesAsync(
            request.Search,
            request.OnlyWithBalance,
            request.Page,
            request.PageSize,
            ct
        );

        var responses = items
            .Select(x => new ReceivableResponse(
                x.BookingId,
                x.BookingCode,
                x.BookingName,
                x.CustomerName,
                x.Currency,
                x.TotalAmount,
                x.PaidAmount,
                x.TotalAmount - x.PaidAmount,
                x.TravelDate,
                x.BookingStatus
            ))
            .ToList();

        return new PagedResponse<ReceivableResponse>(
            responses,
            total,
            request.Page,
            request.PageSize
        );
    }
}
