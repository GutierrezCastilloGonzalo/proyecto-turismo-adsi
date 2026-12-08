using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Repositories;

namespace Billing.Infrastructure.Repositories;

public sealed class PaymentHolderRepository(DbContext context)
    : EntityRepository<PaymentHolder>(context),
        IPaymentHolderRepository
{
    public async Task<IReadOnlyList<PaymentHolder>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    /// <summary>
    /// Agrega en SQL y no en memoria: recorrer reserva por reserva para sumar sus abonos sería un
    /// N+1 que crece con el histórico de la agencia, justo la tabla que más crece.
    /// </summary>
    public async Task<(IReadOnlyList<BookingReceivable> Items, int Total)> SearchReceivablesAsync(
        string? search,
        bool onlyWithBalance,
        int page,
        int pageSize,
        CancellationToken ct = default
    )
    {
        // Se parte de las reservas y no de los titulares agrupados: EF no traduce un
        // `g.First().Booking` dentro del GroupBy. Una reserva entra sólo si tiene titular —sin
        // titular no hay a quién cobrarle— y no está cancelada.
        var bookings = Context
            .Set<Sales.Domain.Entities.Booking>()
            .Where(b =>
                b.IsActive
                && b.Status != Sales.Domain.Entities.Booking.StatusCancelled
                && Context.Set<PaymentHolder>().Any(h => h.IsActive && h.BookingId == b.Id)
            );

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            bookings = bookings.Where(b =>
                b.Code.ToLower().Contains(term)
                || Context
                    .Set<PaymentHolder>()
                    .Any(h =>
                        h.IsActive && h.BookingId == b.Id && h.FullName.ToLower().Contains(term)
                    )
            );
        }

        if (onlyWithBalance)
            bookings = bookings.Where(b =>
                b.TotalAmount
                > Context
                    .Set<Payment>()
                    .Where(p =>
                        p.IsActive
                        && p.Status == PaymentStatus.Approved
                        && p.PaymentHolder.BookingId == b.Id
                    )
                    .Sum(p => p.ReversesPaymentId == null ? p.ConvertedAmount : -p.ConvertedAmount)
            );

        var total = await bookings.CountAsync(ct);

        // Se materializa antes de armar el DTO porque DisplayName se calcula en C# y no se puede
        // traducir a SQL. La página ya viene recortada, así que no trae de más.
        var page_ = await bookings
            .Include(b => b.Customer)
                .ThenInclude(c => c.Person)
            .OrderBy(b => b.TravelDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                Booking = b,
                // El neto: los abonos suman y las devoluciones restan, sólo los aprobados.
                PaidAmount = Context
                    .Set<Payment>()
                    .Where(p =>
                        p.IsActive
                        && p.Status == PaymentStatus.Approved
                        && p.PaymentHolder.BookingId == b.Id
                    )
                    .Sum(p => p.ReversesPaymentId == null ? p.ConvertedAmount : -p.ConvertedAmount),
            })
            .ToListAsync(ct);

        var rows = page_
            .Select(x => new BookingReceivable(
                x.Booking.Id,
                x.Booking.Code,
                x.Booking.Name,
                x.Booking.Customer?.Person?.DisplayName ?? string.Empty,
                x.Booking.MainCurrency,
                x.Booking.TotalAmount,
                x.PaidAmount,
                x.Booking.TravelDate,
                x.Booking.Status
            ))
            .ToList();

        return (rows, total);
    }

    public async Task<decimal> SumAssignedAmountAsync(
        Guid bookingId,
        Guid? excludeHolderId = null,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x =>
                x.IsActive
                && x.BookingId == bookingId
                && (excludeHolderId == null || x.Id != excludeHolderId)
            )
            .SumAsync(x => (decimal?)x.AssignedAmount, ct)
        ?? 0m;
}
