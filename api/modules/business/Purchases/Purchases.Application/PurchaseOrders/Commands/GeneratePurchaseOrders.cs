using Catalog.Domain.I18n;
using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Sales.Application;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Commands;

/// <summary>
/// Pide a los proveedores los costos del itinerario de una reserva confirmada. <c>CostIds</c> null
/// = todos los elegibles. Agrupa por (proveedor, moneda) y suma al borrador de ese par si ya existe.
/// </summary>
public sealed record GeneratePurchaseOrdersCommand(
    Guid BookingId,
    IReadOnlyList<Guid>? CostIds = null
) : IRequest<GeneratePurchaseOrdersResponse>;

public sealed class GeneratePurchaseOrdersValidator
    : AbstractValidator<GeneratePurchaseOrdersCommand>
{
    /// <summary>Un paquete grande no pasa de unas decenas de costos; el tope corta abusos.</summary>
    public const int MaxCostIds = 500;

    public GeneratePurchaseOrdersValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty().WithMessage("La reserva es obligatoria.");

        When(
            x => x.CostIds is not null,
            () =>
            {
                RuleFor(x => x.CostIds!)
                    .NotEmpty()
                    .WithMessage(
                        "Indica al menos un costo, o no envíes la lista para tomar todos los elegibles."
                    )
                    .Must(ids => ids.Count <= MaxCostIds)
                    .WithMessage($"No se pueden pedir más de {MaxCostIds} costos a la vez.")
                    .Must(ids => ids.Distinct().Count() == ids.Count)
                    .WithMessage("La lista de costos tiene ids repetidos.");
                RuleForEach(x => x.CostIds!)
                    .NotEmpty()
                    .WithMessage("Un id de costo no puede ser vacío.");
            }
        );
    }
}

public sealed class GeneratePurchaseOrdersHandler(
    IUnitOfWork uow,
    IValidator<GeneratePurchaseOrdersCommand> validator,
    IDistributedSyncLock syncLock,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    IPurchaseOrderRepository orders,
    SaleTextFreezer freezer
) : CommandHandler<GeneratePurchaseOrdersCommand, GeneratePurchaseOrdersResponse>(uow, validator)
{
    /// <summary>Mismo lock para el código y para leer qué costos están libres.</summary>
    public const string LockName = "purchase-order-code-gen";

    /// <summary>Un servicio sin nombre en ningún idioma (dato roto): la línea lo exige igual.</summary>
    public const string FallbackServiceName = "Servicio sin nombre";

    private const string ServiceNameField = "name";

    protected override async Task<GeneratePurchaseOrdersResponse> Execute(
        GeneratePurchaseOrdersCommand request,
        CancellationToken ct
    )
    {
        // ANTES de leer nada: dos generaciones simultáneas verían los mismos costos libres y el
        // mismo conteo de códigos (23505 en el índice de costo vivo o en el código).
        if (!await syncLock.TryAcquireAsync(LockName, ct))
            throw new ConflictException(
                "Otra generación de compras está en curso en este momento, intenta de nuevo."
            );

        // Antes de leer la reserva: si alguien la está cancelando, se espera a que confirme y se
        // lee ya cancelada; y mientras se genera, nadie la puede cancelar (el handler de
        // BookingCancelledEvent anularía los borradores sin ver el que se está creando).
        await orders.LockBookingForShareAsync(request.BookingId, ct);

        var booking =
            await bookings.FindByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");
        if (booking.Status == Booking.StatusCancelled)
            throw new ConflictException("No se generan compras de una reserva cancelada.");
        if (booking.Status != Booking.StatusConfirmed)
            throw new ConflictException("Sólo se generan compras de una reserva confirmada.");

        var dayById = (await days.ListByBookingAsync(booking.Id, ct)).ToDictionary(d => d.Id);
        var costs = (await dayCosts.ListByItineraryIdsAsync([.. dayById.Keys], ct))
            .OrderBy(c => dayById[c.BookingItineraryId].DayNumber)
            .ThenBy(c => c.CreatedAt)
            .ToList();

        if (request.CostIds is { } requested)
        {
            var known = costs.Select(c => c.Id).ToHashSet();
            var unknown = requested.Where(id => !known.Contains(id)).ToList();
            if (unknown.Count > 0)
                throw new NotFoundException(
                    $"Costo con Id '{unknown[0]}' no encontrado en el itinerario de esta reserva."
                );
            var wanted = requested.ToHashSet();
            costs = [.. costs.Where(c => wanted.Contains(c.Id))];
        }

        // Bloqueadas antes de leerlas: un borrador que alguien está enviando o anulando no recibe
        // líneas nuevas; se espera y, si ya no es borrador, se abre otra orden.
        var existing = await orders.ListByBookingForUpdateAsync(booking.Id, ct);
        var alreadyOrdered = existing
            .Where(o => o.IsLive)
            .SelectMany(o => o.Lines)
            .Where(l => l.BookingItineraryCostId is not null)
            .Select(l => l.BookingItineraryCostId!.Value)
            .ToHashSet();
        var drafts = existing
            .Where(o => o.Status == PurchaseOrder.StatusDraft)
            .Select(o => new ExistingDraft(o.Id, o.SupplierId, o.CurrencyId))
            .ToList();

        var plan = PurchaseOrderGenerationPlanner.Plan(
            [
                .. costs.Select(c => new GenerationCandidate(
                    c.Id,
                    c.SupplierId,
                    c.CurrencyId,
                    c.BillingUnit,
                    c.UnitPrice
                )),
            ],
            alreadyOrdered,
            drafts
        );

        var costById = costs.ToDictionary(c => c.Id);
        var serviceNames = await ServiceNamesAsync(booking, plan, costById, ct);

        var year = DateTime.UtcNow.Year;
        // Se lee UNA vez y se numera en memoria: con N órdenes nuevas en la misma transacción, N
        // lecturas devolverían el mismo conteo (las nuevas todavía no están guardadas).
        var nextNumber = plan.Orders.Any(p => p.ExistingOrderId is null)
            ? await orders.CountByYearAsync(year, ct) + 1
            : 0;

        var existingById = existing.ToDictionary(o => o.Id);
        var created = new List<PurchaseOrder>();
        var updated = new List<PurchaseOrder>();
        foreach (var planned in plan.Orders)
        {
            var isNew = planned.ExistingOrderId is null;
            var order = isNew
                ? new PurchaseOrder(
                    $"OC-{year}-{nextNumber++:D4}",
                    booking.Id,
                    planned.SupplierId,
                    planned.CurrencyId
                )
                : existingById[planned.ExistingOrderId!.Value];

            foreach (var costId in planned.CostIds)
            {
                var cost = costById[costId];
                var dayNumber = dayById[cost.BookingItineraryId].DayNumber;
                order.AddLine(
                    cost.Id,
                    cost.ServiceId,
                    serviceNames[cost.ServiceId],
                    dayNumber,
                    booking.TravelDate?.AddDays(dayNumber - 1),
                    cost.BillingUnit,
                    cost.Quantity,
                    cost.UnitPrice!.Value
                );
            }

            if (isNew)
            {
                orders.Add(order);
                created.Add(order);
            }
            else
                updated.Add(order);
        }

        // Los costos traen proveedor (con persona) y moneda cargados; una orden nueva no.
        var supplierNames = costs
            .Where(c => c.SupplierId is not null)
            .GroupBy(c => c.SupplierId!.Value)
            .ToDictionary(g => g.Key, g => g.First().Supplier?.Person?.DisplayName);
        var currencyCodes = costs
            .Where(c => c.CurrencyId is not null)
            .GroupBy(c => c.CurrencyId!.Value)
            .ToDictionary(g => g.Key, g => g.First().Currency?.Code);

        // Un borrador nunca recibió pagos (sólo SENT/CONFIRMED los admiten) y la reserva está
        // confirmada (QUOTE y CANCELLED se rechazaron arriba).
        PurchaseOrderResponse Map(PurchaseOrder o) =>
            o.ToResponse(
                supplierNames.GetValueOrDefault(o.SupplierId),
                currencyCodes.GetValueOrDefault(o.CurrencyId),
                paidAmount: 0m,
                bookingIsCancelled: false,
                bookingCode: booking.Code
            );

        return new GeneratePurchaseOrdersResponse(
            [.. created.Select(Map)],
            [.. updated.Select(Map)],
            [.. plan.Skipped.Select(s => new SkippedCostResponse(s.CostId, s.Reason))]
        );
    }

    /// <summary>
    /// Nombre del servicio en el idioma de la reserva, con el mismo fallback que el resto de los
    /// textos congelados de la venta (preferido → español → cualquiera).
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, string>> ServiceNamesAsync(
        Booking booking,
        GenerationPlan plan,
        IReadOnlyDictionary<Guid, BookingItineraryCost> costById,
        CancellationToken ct
    )
    {
        var serviceIds = plan
            .Orders.SelectMany(p => p.CostIds)
            .Select(id => costById[id].ServiceId)
            .Distinct()
            .ToList();
        var frozen = await freezer.FreezeAsync(
            CatalogEntityTypes.Service,
            serviceIds,
            ServiceNameField,
            booking.Language?.Code ?? string.Empty,
            ct
        );
        return serviceIds.ToDictionary(
            id => id,
            id => frozen.Values.GetValueOrDefault(id) ?? FallbackServiceName
        );
    }
}
