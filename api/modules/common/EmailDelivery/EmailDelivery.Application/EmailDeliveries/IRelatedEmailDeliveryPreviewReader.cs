using EmailDelivery.Application.EmailDeliveries.Dtos;

namespace EmailDelivery.Application.EmailDeliveries;

/// <summary>
/// Lectura acotada y sanitizada de la última entrega enviada para una entidad relacionada.
/// Los consumidores no reciben la entidad de outbox ni el contenido HTML persistido.
/// </summary>
public interface IRelatedEmailDeliveryPreviewReader
{
    Task<EmailDeliveryRelatedPreview?> FindLatestSentAsync(
        Guid branchId,
        string relatedEntityType,
        Guid relatedEntityId,
        CancellationToken ct
    );
}
