namespace EmailDelivery.Application;

/// <summary>Mensaje ya renderizado que un módulo de negocio entrega al outbox común.</summary>
public sealed record EmailDeliveryRequest(
    string DeduplicationKey,
    string Recipient,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    EmailDeliveryContext Context
);
