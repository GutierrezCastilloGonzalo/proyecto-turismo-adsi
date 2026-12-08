namespace EmailDelivery.Domain.Enums;

/// <summary>Estado durable de un correo que se entrega fuera del request HTTP.</summary>
public enum EmailDeliveryStatus
{
    Pending,
    Sending,
    RetryScheduled,
    Sent,
    Failed,
    Skipped,
}
