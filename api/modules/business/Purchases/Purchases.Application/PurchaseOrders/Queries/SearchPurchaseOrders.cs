using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Purchases.Application.PurchaseOrders.Queries;

/// <summary>
/// Órdenes de compra de la más nueva a la más vieja, anuladas incluidas, con lo pagado y el
/// saldo. La sección "Órdenes de compra/servicios" de la ficha del proveedor la pide con
/// <c>SupplierId</c>. No hereda <see cref="PagedRequest"/> (mismo criterio que
/// <c>SearchPayablesQuery</c>): OpenAPI expone sólo estos cuatro parámetros. <c>Page</c> tiene
/// tope para que <c>(Page - 1) * PageSize</c> no desborde un <c>int</c>.
/// </summary>
public sealed class SearchPurchaseOrdersQuery
    : IRequest<PagedResponse<PurchaseOrderSummaryResponse>>
{
    public Guid? SupplierId { get; init; }

    /// <summary><c>DRAFT</c>, <c>SENT</c>, <c>CONFIRMED</c> o <c>CANCELLED</c>. Sin valor: todos.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class SearchPurchaseOrdersQueryValidator
    : AbstractValidator<SearchPurchaseOrdersQuery>
{
    public SearchPurchaseOrdersQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => PurchaseOrder.AllowedStatuses.Contains(status))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage(
                $"El estado no es válido. Valores permitidos: {string.Join(", ", PurchaseOrder.AllowedStatuses)}."
            );
        RuleFor(x => x.Page)
            .InclusiveBetween(1, int.MaxValue / PaginationLimits.MaxPageSize)
            .WithMessage("La página debe ser mayor a cero.");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PaginationLimits.MaxPageSize)
            .WithMessage(
                $"El tamaño de página debe estar entre 1 y {PaginationLimits.MaxPageSize}."
            );
    }
}

public sealed class SearchPurchaseOrdersQueryHandler(
    IPurchaseOrderRepository orders,
    IValidator<SearchPurchaseOrdersQuery> validator
) : IRequestHandler<SearchPurchaseOrdersQuery, PagedResponse<PurchaseOrderSummaryResponse>>
{
    public async Task<PagedResponse<PurchaseOrderSummaryResponse>> Handle(
        SearchPurchaseOrdersQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (items, total) = await orders.SearchAsync(
            request.SupplierId,
            request.Status,
            request.Page,
            request.PageSize,
            ct
        );

        return new PagedResponse<PurchaseOrderSummaryResponse>(
            [.. items.Select(x => x.ToResponse())],
            total,
            request.Page,
            request.PageSize
        );
    }
}
