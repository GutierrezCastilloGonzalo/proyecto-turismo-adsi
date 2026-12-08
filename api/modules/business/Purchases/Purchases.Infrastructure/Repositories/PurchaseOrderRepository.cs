using Microsoft.EntityFrameworkCore;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Purchases.Infrastructure.Repositories;

public sealed class PurchaseOrderRepository(DbContext context)
    : EntityRepository<PurchaseOrder>(context),
        IPurchaseOrderRepository
{
    /// <summary>El detalle siempre trae las líneas: sin ellas no hay total que explicar.</summary>
    protected override IQueryable<PurchaseOrder> ApplyIncludes(IQueryable<PurchaseOrder> query) =>
        query.Include(x => x.Lines);

    public async Task<IReadOnlyList<PurchaseOrder>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Include(x => x.Lines)
            .Include(x => x.Supplier)
                .ThenInclude(x => x.Person)
            .Include(x => x.Currency)
            .Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public Task<PurchaseOrder?> FindDetailByIdAsync(Guid id, CancellationToken ct = default) =>
        Query()
            .Include(x => x.Lines)
            .Include(x => x.Supplier)
                .ThenInclude(x => x.Person)
            .Include(x => x.Currency)
            .Include(x => x.Booking)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<PurchaseOrder?> FindDetailByIdForUpdateAsync(
        Guid id,
        CancellationToken ct = default
    )
    {
        // Sentencia aparte y primero: la lectura de abajo arranca después de obtener el lock, así
        // que ve lo último que confirmó quien lo tenía.
        await Context.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM purchases.purchase_orders WHERE "Id" = {id} FOR UPDATE""",
            ct
        );
        return await FindDetailByIdAsync(id, ct);
    }

    public async Task<IReadOnlyList<PurchaseOrder>> ListByBookingForUpdateAsync(
        Guid bookingId,
        CancellationToken ct = default
    )
    {
        await Context.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM purchases.purchase_orders WHERE "BookingId" = {bookingId} ORDER BY "Id" FOR UPDATE""",
            ct
        );
        return await ListByBookingAsync(bookingId, ct);
    }

    public async Task LockBookingForShareAsync(Guid bookingId, CancellationToken ct = default) =>
        await Context.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM sales.bookings WHERE "Id" = {bookingId} FOR SHARE""",
            ct
        );

    public async Task LockBookingForUpdateAsync(Guid bookingId, CancellationToken ct = default) =>
        await Context.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM sales.bookings WHERE "Id" = {bookingId} FOR NO KEY UPDATE""",
            ct
        );

    /// <summary>Por prefijo de código y no por fecha: el código es lo que no puede repetirse.</summary>
    public Task<int> CountByYearAsync(int year, CancellationToken ct = default)
    {
        var prefix = $"OC-{year}-";
        return Query().CountAsync(x => x.Code.StartsWith(prefix), ct);
    }

    /// <summary>
    /// Agrega en SQL y no en memoria (mismo criterio que las cuentas por cobrar de Billing): sumar
    /// los pagos orden por orden sería un N+1 que crece con el histórico de la agencia.
    /// </summary>
    public async Task<(
        IReadOnlyList<PayableOrder> Items,
        int Total,
        IReadOnlyList<PayableCurrencyTotal> Totals
    )> SearchPayablesAsync(
        Guid? supplierId,
        Guid? currencyId,
        DateOnly? dueBefore,
        int page,
        int pageSize,
        CancellationToken ct = default
    )
    {
        // SENT/CONFIRMED son órdenes vivas: para ellas BalanceFor es total − pagado. Una anulada
        // no debe nada (lo que se le pagó es una devolución pendiente, no deuda).
        var orders = Query()
            .AsNoTracking()
            .Where(o =>
                o.Status == PurchaseOrder.StatusSent || o.Status == PurchaseOrder.StatusConfirmed
            );
        if (supplierId is not null)
            orders = orders.Where(o => o.SupplierId == supplierId);
        if (currencyId is not null)
            orders = orders.Where(o => o.CurrencyId == currencyId);
        if (dueBefore is not null)
            orders = orders.Where(o => o.PaymentDueDate != null && o.PaymentDueDate <= dueBefore);

        var payable = orders.Where(o =>
            o.TotalAmount
            > Context
                .Set<SupplierPayment>()
                .Where(p => p.IsActive && p.PurchaseOrderId == o.Id)
                .Sum(p => p.Amount)
        );

        var total = await payable.CountAsync(ct);

        var totals = await payable
            .Select(o => new
            {
                o.CurrencyId,
                CurrencyCode = o.Currency.Code,
                Balance = o.TotalAmount
                    - Context
                        .Set<SupplierPayment>()
                        .Where(p => p.IsActive && p.PurchaseOrderId == o.Id)
                        .Sum(p => p.Amount),
            })
            .GroupBy(x => new { x.CurrencyId, x.CurrencyCode })
            .Select(g => new
            {
                g.Key.CurrencyId,
                g.Key.CurrencyCode,
                Count = g.Count(),
                Balance = g.Sum(x => x.Balance),
            })
            .OrderBy(x => x.CurrencyCode)
            .ToListAsync(ct);

        // La persona del proveedor se materializa porque DisplayName se calcula en C#. La página
        // ya viene recortada, así que no trae de más.
        var rows = await payable
            .OrderBy(o => o.PaymentDueDate == null)
            .ThenBy(o => o.PaymentDueDate)
            .ThenBy(o => o.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id,
                o.Code,
                o.BookingId,
                BookingCode = o.Booking.Code,
                o.SupplierId,
                SupplierPerson = o.Supplier.Person,
                o.CurrencyId,
                CurrencyCode = o.Currency.Code,
                o.Status,
                o.PaymentDueDate,
                o.TotalAmount,
                PaidAmount = Context
                    .Set<SupplierPayment>()
                    .Where(p => p.IsActive && p.PurchaseOrderId == o.Id)
                    .Sum(p => p.Amount),
            })
            .ToListAsync(ct);

        return (
            [
                .. rows.Select(x => new PayableOrder(
                    x.Id,
                    x.Code,
                    x.BookingId,
                    x.BookingCode,
                    x.SupplierId,
                    x.SupplierPerson.DisplayName,
                    x.CurrencyId,
                    x.CurrencyCode,
                    x.Status,
                    x.PaymentDueDate,
                    x.TotalAmount,
                    x.PaidAmount
                )),
            ],
            total,
            [
                .. totals.Select(x => new PayableCurrencyTotal(
                    x.CurrencyId,
                    x.CurrencyCode,
                    x.Count,
                    x.Balance
                )),
            ]
        );
    }

    /// <summary>
    /// Mismo criterio que <see cref="SearchPayablesAsync"/>: lo pagado es una subconsulta por fila
    /// sobre <c>supplier_payments</c> (índice por orden) y sólo la página viaja a memoria.
    /// </summary>
    public async Task<(IReadOnlyList<PurchaseOrderSummaryRow> Items, int Total)> SearchAsync(
        Guid? supplierId,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default
    )
    {
        var orders = Query().AsNoTracking();
        if (supplierId is not null)
            orders = orders.Where(o => o.SupplierId == supplierId);
        if (!string.IsNullOrWhiteSpace(status))
            orders = orders.Where(o => o.Status == status);

        var total = await orders.CountAsync(ct);

        // La persona del proveedor se materializa porque DisplayName se calcula en C#.
        var rows = await orders
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id,
                o.Code,
                o.Status,
                o.BookingId,
                BookingCode = o.Booking.Code,
                BookingIsCancelled = o.Booking.Status
                    == Sales.Domain.Entities.Booking.StatusCancelled,
                o.SupplierId,
                SupplierPerson = o.Supplier.Person,
                o.CurrencyId,
                CurrencyCode = o.Currency.Code,
                o.PaymentDueDate,
                o.TotalAmount,
                PaidAmount = Context
                    .Set<SupplierPayment>()
                    .Where(p => p.IsActive && p.PurchaseOrderId == o.Id)
                    .Sum(p => p.Amount),
                o.SentAt,
                o.CreatedAt,
            })
            .ToListAsync(ct);

        return (
            [
                .. rows.Select(x => new PurchaseOrderSummaryRow(
                    x.Id,
                    x.Code,
                    x.Status,
                    x.BookingId,
                    x.BookingCode,
                    x.BookingIsCancelled,
                    x.SupplierId,
                    x.SupplierPerson.DisplayName,
                    x.CurrencyId,
                    x.CurrencyCode,
                    x.PaymentDueDate,
                    x.TotalAmount,
                    x.PaidAmount,
                    x.SentAt,
                    x.CreatedAt
                )),
            ],
            total
        );
    }
}
