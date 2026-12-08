namespace EmailDelivery.Application;

/// <summary>
/// Contexto operativo aportado por el productor. Mantiene EmailDelivery reutilizable y evita que
/// módulos de negocio dependan de su modelo de dominio para encolar una entrega.
/// </summary>
public sealed record EmailDeliveryContext(
    Guid BranchId,
    string MessageTypeCode,
    string MessageTypeLabel,
    string RelatedEntityType,
    Guid RelatedEntityId
);
