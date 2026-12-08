using EmailDelivery.Domain.Enums;
using EmailDelivery.Domain.ValueObjects;

namespace EmailDelivery.Application.EmailDeliveries.Dtos;

public sealed record EmailDeliveryActorResponse(Guid AccountId, string DisplayName);

public sealed record EmailDeliveryListItemResponse(
    Guid Id,
    Guid BranchId,
    string MessageTypeCode,
    string MessageTypeLabel,
    string RelatedEntityType,
    Guid RelatedEntityId,
    string? MaskedRecipient,
    EmailDeliveryStatusInfo Status,
    int AttemptCount,
    int MaxAttempts,
    int ManualRetryCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastAttemptAt,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? SentAt,
    string? LastErrorCode,
    string? LastErrorLabel,
    bool CanRetry
);

public sealed record EmailDeliveryDetailResponse(
    Guid Id,
    Guid BranchId,
    string MessageTypeCode,
    string MessageTypeLabel,
    string RelatedEntityType,
    Guid RelatedEntityId,
    string? MaskedRecipient,
    EmailDeliveryStatusInfo Status,
    int AttemptCount,
    int MaxAttempts,
    int ManualRetryCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastAttemptAt,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? SentAt,
    string? LastErrorCode,
    string? LastErrorLabel,
    string? SkipReasonLabel,
    DateTimeOffset? LastManualRetryAt,
    EmailDeliveryActorResponse? LastManualRetryActor,
    bool CanRetry,
    EmailDeliveryContentPreviewResponse? ContentPreview = null
);

/// <summary>
/// Snapshot HTML de una entrega. Sólo se expone bajo solicitud explícita del detalle autorizado;
/// el frontend debe renderizarlo en un contexto aislado.
/// </summary>
public sealed record EmailDeliveryContentPreviewResponse(
    string Html,
    string ContentType = "text/html; charset=utf-8"
);

public enum EmailDeliveryOperationalState
{
    Operational,
    AttentionRequired,
    NoRecentActivity,
}

public sealed record EmailDeliveryOperationalStateInfo(
    EmailDeliveryOperationalState Value,
    string Code,
    string Label
);

public sealed record EmailDeliveryOverviewResponse(
    int RequiresAttentionCount,
    int InProgressCount,
    DateTimeOffset? OldestPendingAt,
    DateTimeOffset? LastSentAt,
    EmailDeliveryOperationalStateInfo State
);

/// <summary>
/// Conteos completos de la bandeja operativa dentro del scope organizacional actual.
/// No contiene contenido ni datos de contacto del correo.
/// </summary>
public sealed record EmailDeliveryInboxSummaryResponse(
    int TotalCount,
    int RequiresAttentionCount,
    int InProgressCount,
    int CompletedCount,
    IReadOnlyCollection<EmailDeliveryMessageTypeSummaryResponse> MessageTypes
);

public sealed record EmailDeliveryMessageTypeSummaryResponse(string Code, string Label, int Count);
