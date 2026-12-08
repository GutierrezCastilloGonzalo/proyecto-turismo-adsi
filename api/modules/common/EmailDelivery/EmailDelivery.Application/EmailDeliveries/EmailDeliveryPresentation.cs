using EmailDelivery.Application.EmailDeliveries.Dtos;
using EmailDelivery.Domain.Entities;
using EmailDelivery.Domain.Enums;
using EmailDelivery.Domain.ValueObjects;

namespace EmailDelivery.Application.EmailDeliveries;

internal static class EmailDeliveryPresentation
{
    public static EmailDeliveryListItemResponse ToListItem(EmailOutboxMessage message) =>
        new(
            message.Id,
            message.BranchId!.Value,
            message.MessageTypeCode!,
            message.MessageTypeLabel!,
            message.RelatedEntityType!,
            message.RelatedEntityId!.Value,
            EmailDeliveryPreviewSanitizer.MaskRecipient(message.Recipient),
            EmailDeliveryStatusInfo.From(message.Status),
            message.AttemptCount,
            message.MaxAttempts,
            message.ManualRetryCount,
            message.CreatedAt,
            message.LastAttemptAt,
            message.NextAttemptAt,
            message.SentAt,
            message.LastErrorCode,
            FailureLabel(message.LastErrorCode, message.LastError),
            CanRetry(message)
        );

    public static EmailDeliveryDetailResponse ToDetail(EmailOutboxMessage message) =>
        ToDetail(
            new EmailDeliveryDetailData(
                message.Id,
                message.BranchId!.Value,
                message.MessageTypeCode!,
                message.MessageTypeLabel!,
                message.RelatedEntityType!,
                message.RelatedEntityId!.Value,
                message.Recipient,
                message.Status,
                message.AttemptCount,
                message.MaxAttempts,
                message.ManualRetryCount,
                message.CreatedAt,
                message.LastAttemptAt,
                message.NextAttemptAt,
                message.SentAt,
                message.LastErrorCode,
                message.LastError,
                message.SkipReason,
                message.LastManualRetryAt,
                message.LastManualRetryActor,
                null
            )
        );

    public static EmailDeliveryDetailResponse ToDetail(EmailDeliveryDetailData message) =>
        new(
            message.Id,
            message.BranchId,
            message.MessageTypeCode,
            message.MessageTypeLabel,
            message.RelatedEntityType,
            message.RelatedEntityId,
            EmailDeliveryPreviewSanitizer.MaskRecipient(message.Recipient),
            EmailDeliveryStatusInfo.From(message.Status),
            message.AttemptCount,
            message.MaxAttempts,
            message.ManualRetryCount,
            message.CreatedAt,
            message.LastAttemptAt,
            message.NextAttemptAt,
            message.SentAt,
            message.LastErrorCode,
            FailureLabel(message.LastErrorCode, message.LastError),
            SkipReasonLabel(message.SkipReason),
            message.LastManualRetryAt,
            message.LastManualRetryActor is { } actor
                ? new EmailDeliveryActorResponse(actor.AccountId, ActorDisplayName(actor))
                : null,
            CanRetry(message.Status, message.Recipient),
            message.HtmlBody is null
                ? null
                : new EmailDeliveryContentPreviewResponse(message.HtmlBody)
        );

    public static bool CanRetry(EmailOutboxMessage message) =>
        CanRetry(message.Status, message.Recipient);

    private static bool CanRetry(EmailDeliveryStatus status, string? recipient) =>
        status == EmailDeliveryStatus.Failed && !string.IsNullOrWhiteSpace(recipient);

    private static string? FailureLabel(string? code, string? fallback) =>
        code switch
        {
            "AuthenticationException" => "La autenticación del correo fue rechazada.",
            "FormatException" or "ArgumentException" =>
                "La configuración o el destinatario no es válido.",
            "DELIVERY_INTERRUPTED" => "El proceso se interrumpió antes de completar el envío.",
            "LEASE_EXPIRED" => "El intento anterior excedió el tiempo permitido.",
            null when string.IsNullOrWhiteSpace(fallback) => null,
            _ => "No se pudo completar la entrega del correo.",
        };

    private static string? SkipReasonLabel(string? code) =>
        code switch
        {
            "PRIMARY_GUEST_HAS_NO_EMAIL" =>
                "El huésped titular no tiene un correo principal activo.",
            null => null,
            _ => "El correo fue omitido por una condición de entrega.",
        };

    // ActorSnapshot.DisplayName can fall back to the email address. The operational response
    // must never expose it, even indirectly.
    private static string ActorDisplayName(Setup.Domain.ValueObjects.ActorSnapshot actor) =>
        actor.FullName ?? actor.Alias ?? "Usuario";
}

internal sealed record EmailDeliveryDetailData(
    Guid Id,
    Guid BranchId,
    string MessageTypeCode,
    string MessageTypeLabel,
    string RelatedEntityType,
    Guid RelatedEntityId,
    string? Recipient,
    EmailDeliveryStatus Status,
    int AttemptCount,
    int MaxAttempts,
    int ManualRetryCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastAttemptAt,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? SentAt,
    string? LastErrorCode,
    string? LastError,
    string? SkipReason,
    DateTimeOffset? LastManualRetryAt,
    Setup.Domain.ValueObjects.ActorSnapshot? LastManualRetryActor,
    string? HtmlBody
);
