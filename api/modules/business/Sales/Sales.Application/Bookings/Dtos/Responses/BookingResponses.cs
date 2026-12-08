using Sales.Application.BookingItems.Dtos;

namespace Sales.Application.Bookings.Dtos;

/// <summary>Aviso no bloqueante (PAX excedido, PAX asumido, vendedor sin perfil, ...).</summary>
public sealed record BookingWarning(string Code, string Detail);

/// <summary>
/// <c>Name</c> nunca viene vacío: escrito por el asesor (<c>NameIsCustom</c>) o armado con los
/// tours de las líneas; sin líneas es el código. <c>TravelDate</c> es null sólo en cotización.
/// </summary>
public sealed record BookingResponse(
    Guid Id,
    string Code,
    string Name,
    bool NameIsCustom,
    Guid CustomerId,
    string? CustomerName,
    Guid SellerId,
    string? SellerName,
    Guid LanguageId,
    string LanguageName,
    DateOnly? TravelDate,
    string MainCurrency,
    int PaxCount,
    string Status,
    decimal TotalAmount,
    IReadOnlyList<BookingItemResponse> Items,
    IReadOnlyList<BookingWarning> Warnings,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed record MessageResponse(string Message);
