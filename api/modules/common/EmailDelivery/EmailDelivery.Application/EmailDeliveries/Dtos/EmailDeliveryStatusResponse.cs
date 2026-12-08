using EmailDelivery.Domain.ValueObjects;
using Setup.Domain.ValueObjects;

namespace EmailDelivery.Application.EmailDeliveries.Dtos;

/// <summary>
/// Contrato de borde del estado de una entrega. Deriva su valor y etiqueta del VO dueño del enum.
/// </summary>
public sealed record EmailDeliveryStatusResponse(string Value, string Code, WordForms Label)
{
    public static EmailDeliveryStatusResponse From(EmailDeliveryStatusInfo status) =>
        new(status.Value.ToString(), status.Code, status.Label);
}
