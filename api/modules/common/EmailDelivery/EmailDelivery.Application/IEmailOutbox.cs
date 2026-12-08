namespace EmailDelivery.Application;

/// <summary>Puerto transaccional: encola, pero nunca envía dentro del request.</summary>
public interface IEmailOutbox
{
    void Enqueue(EmailDeliveryRequest request);

    void EnqueueSkipped(string deduplicationKey, string reason, EmailDeliveryContext context);
}
