using FluentValidation;
using MediatR;
using Purchases.Application.Payables.Dtos;
using Purchases.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Purchases.Application.Payables.Queries;

/// <summary>
/// Cuentas por pagar: qué se le debe a cada proveedor y cuánto, con el saldo por moneda. Sólo
/// órdenes enviadas o confirmadas con saldo; un borrador todavía no es deuda y una anulada no debe
/// nada.
/// </summary>
public sealed class SearchPayablesQuery : IRequest<PayablesResponse>
{
    public Guid? SupplierId { get; init; }
    public Guid? CurrencyId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;

    /// <summary>Vencen hasta ese día inclusive. Con filtro, las órdenes sin vencimiento no salen.</summary>
    public DateOnly? DueBefore { get; init; }
}

public sealed class SearchPayablesQueryValidator : AbstractValidator<SearchPayablesQuery>
{
    public SearchPayablesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("La página debe ser mayor a cero.");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PaginationLimits.MaxPageSize)
            .WithMessage(
                $"El tamaño de página debe estar entre 1 y {PaginationLimits.MaxPageSize}."
            );
    }
}

public sealed class SearchPayablesQueryHandler(
    IPurchaseOrderRepository orders,
    IValidator<SearchPayablesQuery> validator
) : IRequestHandler<SearchPayablesQuery, PayablesResponse>
{
    public async Task<PayablesResponse> Handle(SearchPayablesQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (items, total, totals) = await orders.SearchPayablesAsync(
            request.SupplierId,
            request.CurrencyId,
            request.DueBefore,
            request.Page,
            request.PageSize,
            ct
        );

        return new PayablesResponse(
            [
                .. items.Select(x => new PayableResponse(
                    x.PurchaseOrderId,
                    x.Code,
                    x.BookingId,
                    x.BookingCode,
                    x.SupplierId,
                    x.SupplierName,
                    x.CurrencyId,
                    x.CurrencyCode,
                    x.Status,
                    x.PaymentDueDate,
                    x.TotalAmount,
                    x.PaidAmount,
                    x.TotalAmount - x.PaidAmount
                )),
            ],
            total,
            request.Page,
            request.PageSize,
            [
                .. totals.Select(t => new PayableCurrencyTotalResponse(
                    t.CurrencyId,
                    t.CurrencyCode,
                    t.OrderCount,
                    t.Balance
                )),
            ]
        );
    }
}
