using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Billing.Domain.Entities;

/// <summary>
/// Quién responde por el pago de una reserva. No es "quién viaja" ni "quién compró": es la cuenta
/// por cobrar real de la agencia. <see cref="AssignedAmount"/> va siempre en la moneda principal de
/// la reserva, y es lo que se persigue cobrar.
///
/// <para>
/// El caso normal es un único titular con el 100% del total. Varios titulares existen sólo cuando
/// la agencia de verdad va a cobrarle por separado a cada uno; repartir el gasto entre amigos no se
/// modela acá — eso es información comercial de la reserva, no una cuenta por cobrar.
/// </para>
/// </summary>
public sealed class PaymentHolder : AggregateRoot
{
    public const int FullNameMaxLength = 255;

    public Guid BookingId { get; private set; }
    public Sales.Domain.Entities.Booking Booking { get; private set; } = null!;

    public string FullName { get; private set; } = null!;
    public decimal AssignedAmount { get; private set; }

    private PaymentHolder() { }

    public PaymentHolder(Guid bookingId, string fullName, decimal assignedAmount)
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        ValidateFullName(fullName);
        ValidateAssignedAmount(assignedAmount);

        BookingId = bookingId;
        FullName = fullName.Trim();
        AssignedAmount = assignedAmount;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string fullName, decimal assignedAmount)
    {
        ValidateFullName(fullName);
        ValidateAssignedAmount(assignedAmount);

        FullName = fullName.Trim();
        AssignedAmount = assignedAmount;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    private static void ValidateFullName(string fullName)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(fullName),
            "El nombre del titular es obligatorio."
        );
        DomainException.ThrowIf(
            fullName.Trim().Length > FullNameMaxLength,
            $"El nombre del titular no puede superar {FullNameMaxLength} caracteres."
        );
    }

    /// <summary>
    /// Un titular sin monto no es una cuenta por cobrar, es ruido: si no se le va a cobrar nada, no
    /// debería existir la fila.
    /// </summary>
    private static void ValidateAssignedAmount(decimal assignedAmount) =>
        DomainException.ThrowIf(
            assignedAmount <= 0,
            "El monto asignado al titular debe ser mayor a cero."
        );
}
