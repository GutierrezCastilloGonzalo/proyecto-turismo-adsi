using Billing.Domain.Enums;
using Catalog.Domain.Repositories;
using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Billing.Application.Payments;

/// <summary>Reglas que un abono no puede validar solo porque dependen de la reserva o del catálogo.</summary>
public static class PaymentPolicy
{
    public static PaymentMethod ParseMethod(string method) =>
        Enum.TryParse<PaymentMethod>(method, ignoreCase: true, out var parsed)
            ? parsed
            : throw new DomainException(
                $"Forma de pago '{method}' no reconocida. Usa Card, Transfer o Cash."
            );

    /// <summary>
    /// Una reserva cancelada ya no recibe plata. Sí se permite cobrar en cotización: el depósito
    /// suele ser justamente lo que confirma la venta.
    /// </summary>
    public static void EnsureBookingAcceptsPayments(Booking booking)
    {
        if (booking.Status == Booking.StatusCancelled)
            throw new ConflictException(
                "La reserva está cancelada: no se pueden registrar movimientos."
            );
    }

    /// <summary>
    /// El código de moneda se guarda como texto —es una foto de lo que pasó, no una referencia—
    /// pero se verifica contra el catálogo para que nadie escriba una divisa inexistente.
    /// </summary>
    public static async Task EnsureCurrencyExistsAsync(
        ICurrencyRepository currencies,
        string currency,
        CancellationToken ct
    )
    {
        var code = currency.Trim().ToUpperInvariant();
        var exists = await currencies.GetByCodeAsync(code, ct);

        if (exists is null || !exists.IsActive)
            throw new NotFoundException(
                $"La moneda '{code}' no existe o está inactiva en el catálogo."
            );
    }

    /// <summary>
    /// Aprobar de más convertiría la cuenta por cobrar en un saldo a favor silencioso. Se corta acá
    /// y se explica cuánto sobra, para que alguien decida si se ajusta el monto o el abono.
    /// </summary>
    public static void EnsureApprovalFitsAssignment(
        decimal alreadyPaid,
        decimal movementEffect,
        decimal assignedAmount,
        string currency
    )
    {
        var resulting = alreadyPaid + movementEffect;
        if (resulting > assignedAmount)
            throw new ConflictException(
                $"Aprobar este abono dejaría {resulting:N2} {currency} cobrados sobre un monto "
                    + $"asignado de {assignedAmount:N2}. Sobran {resulting - assignedAmount:N2}."
            );
    }
}
