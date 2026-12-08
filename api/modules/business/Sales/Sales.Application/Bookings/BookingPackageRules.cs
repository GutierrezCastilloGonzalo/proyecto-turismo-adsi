using Sales.Domain.Entities;

namespace Sales.Application.Bookings;

/// <summary>
/// Lo que hay que rehacer sobre la cabecera cada vez que cambian las líneas: total y nombre
/// automático. Lo comparten los tres comandos de línea para que ninguno se olvide de una cosa.
/// </summary>
internal static class BookingPackageRules
{
    public static void Refresh(Booking booking, IReadOnlyList<BookingItem> items)
    {
        booking.RecalculateTotal(items.Sum(x => x.Subtotal));
        booking.SetGeneratedName(
            BookingNameGenerator.Generate(
                items.Where(x => x.IsTourLine).OrderBy(x => x.SortOrder).Select(x => x.TourName)
            )
        );
    }

    /// <summary>Orden para una línea de tour nueva: después de la última.</summary>
    public static int NextTourSortOrder(IReadOnlyList<BookingItem> items) =>
        items.Where(x => x.IsTourLine).Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1;
}
