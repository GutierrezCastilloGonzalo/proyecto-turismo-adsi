namespace EmailDelivery.Application.EmailDeliveries.Dtos;

/// <summary>
/// Proyección segura y pequeña para mostrar una comunicación ya enviada dentro de su entidad origen.
/// </summary>
public sealed record EmailDeliveryRelatedPreview(
    Guid Id,
    string MessageTypeCode,
    string MessageTypeLabel,
    EmailDeliveryStatusResponse Status,
    string? MaskedRecipient,
    string Subject,
    string PreviewText,
    DateTimeOffset SentAt
);
