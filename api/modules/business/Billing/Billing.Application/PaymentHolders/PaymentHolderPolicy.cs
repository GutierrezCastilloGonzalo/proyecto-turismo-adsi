using Billing.Domain.Repositories;
using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Billing.Application.PaymentHolders;

/// <summary>
/// Regla compartida entre alta y edición de titulares. Vive acá y no en la entidad porque necesita
/// mirar a los hermanos: un titular por sí solo no puede saber cuánto ya se repartió.
/// </summary>
public static class PaymentHolderPolicy
{
    /// <summary>
    /// No se puede asignar más deuda de la que la reserva tiene. Asignar de más significaría
    /// perseguir plata que nadie debe.
    /// </summary>
    public static async Task EnsureAssignmentFitsAsync(
        IPaymentHolderRepository holders,
        Booking booking,
        decimal assignedAmount,
        Guid? excludeHolderId,
        CancellationToken ct
    )
    {
        var alreadyAssigned = await holders.SumAssignedAmountAsync(booking.Id, excludeHolderId, ct);
        var total = alreadyAssigned + assignedAmount;

        if (total > booking.TotalAmount)
            throw new ConflictException(
                $"Los montos asignados suman {total:N2} y el total de la reserva es "
                    + $"{booking.TotalAmount:N2} {booking.MainCurrency}. "
                    + "Ajusta el monto o el total antes de continuar."
            );
    }
}
