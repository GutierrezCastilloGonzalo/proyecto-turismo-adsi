using Billing.Application.Dtos;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Billing.Application.Payments.Queries;

/// <summary>
/// Bandeja de movimientos de toda la agencia. Existe porque el permiso de aprobar está separado
/// del de registrar: quien valida contra el banco no sabe en qué reservas hay algo esperando, y
/// sin esta vista tendría que abrirlas una por una.
/// </summary>
public sealed class SearchPaymentsQuery
    : PagedRequest,
        IRequest<PagedResponse<PaymentInboxItemResponse>>
{
    /// <summary>Verifying, Approved o Rejected. Sin valor: todos.</summary>
    public string? Status { get; init; }
}

public sealed class SearchPaymentsQueryValidator : AbstractValidator<SearchPaymentsQuery>
{
    public SearchPaymentsQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => Enum.TryParse<PaymentStatus>(status, ignoreCase: true, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage(
                $"Estado no válido. Valores permitidos: {string.Join(", ", Enum.GetNames<PaymentStatus>())}."
            );

        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class SearchPaymentsQueryHandler(
    IPaymentRepository payments,
    IValidator<SearchPaymentsQuery> validator
) : IRequestHandler<SearchPaymentsQuery, PagedResponse<PaymentInboxItemResponse>>
{
    public async Task<PagedResponse<PaymentInboxItemResponse>> Handle(
        SearchPaymentsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (items, total) = await payments.SearchAsync(
            request.Status,
            request.Search,
            request.DateFrom,
            request.DateTo,
            request.Page,
            request.PageSize,
            ct
        );

        var responses = items
            .Select(x => new PaymentInboxItemResponse(
                x.Id,
                x.PaymentHolderId,
                x.PaymentHolder.BookingId,
                x.PaymentHolder.Booking.Code,
                x.PaymentHolder.FullName,
                x.PaymentHolder.Booking.MainCurrency,
                x.ReversesPaymentId,
                x.Amount,
                x.Currency,
                x.ExchangeRate,
                x.ConvertedAmount,
                x.PaymentDate,
                x.Method.ToString(),
                x.Reference,
                x.Receipt?.Url,
                x.Status.ToString(),
                x.CreatedAt
            ))
            .ToList();

        return new PagedResponse<PaymentInboxItemResponse>(
            responses,
            total,
            request.Page,
            request.PageSize
        );
    }
}
