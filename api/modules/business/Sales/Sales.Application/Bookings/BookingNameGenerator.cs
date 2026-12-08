namespace Sales.Application.Bookings;

/// <summary>
/// Nombre automático del paquete: los tours cotizados, en el orden del paquete, unidos por " + ".
/// Un tour repetido aparece una vez. Sin tours devuelve null, y <c>Booking.SetGeneratedName</c>
/// cae al código.
/// </summary>
public static class BookingNameGenerator
{
    public const string Separator = " + ";

    public static string? Generate(IEnumerable<string> tourNamesInOrder)
    {
        var distinct = tourNamesInOrder
            .Select(n => n.Trim())
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return distinct.Count == 0 ? null : string.Join(Separator, distinct);
    }
}
