using EmailDelivery.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.ValueObjects;

namespace EmailDelivery.Domain.Entities;

/// <summary>
/// Entrega durable de un correo ya renderizado. El contenido lo posee el módulo de negocio;
/// este agregado sólo garantiza su ciclo de vida de entrega.
/// </summary>
public sealed class EmailOutboxMessage : AggregateRoot
{
    public Guid? BranchId { get; private set; }
    public string? MessageTypeCode { get; private set; }
    public string? MessageTypeLabel { get; private set; }
    public string? RelatedEntityType { get; private set; }
    public Guid? RelatedEntityId { get; private set; }
    public string DeduplicationKey { get; private set; } = null!;
    public string? Recipient { get; private set; }
    public string Subject { get; private set; } = null!;
    public string HtmlBody { get; private set; } = null!;
    public string PlainTextBody { get; private set; } = null!;
    public EmailDeliveryStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public int MaxAttempts { get; private set; }
    public DateTimeOffset NextAttemptAt { get; private set; }
    public DateTimeOffset? LastAttemptAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public Guid? LeaseId { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    public string? LockedBy { get; private set; }
    public string? LastError { get; private set; }
    public string? LastErrorCode { get; private set; }
    public string? SkipReason { get; private set; }
    public int ManualRetryCount { get; private set; }
    public DateTimeOffset? LastManualRetryAt { get; private set; }
    public ActorSnapshot? LastManualRetryActor { get; private set; }

    private EmailOutboxMessage() { }

    private EmailOutboxMessage(
        string deduplicationKey,
        string? recipient,
        string subject,
        string htmlBody,
        string plainTextBody,
        int maxAttempts,
        EmailDeliveryStatus status,
        string? skipReason,
        EmailDeliveryMessageContext? context
    )
    {
        DeduplicationKey = Require(deduplicationKey, 200, nameof(deduplicationKey));
        Recipient = recipient is null
            ? null
            : Require(recipient, 320, nameof(recipient)).ToLowerInvariant();
        Subject = Require(subject, 300, nameof(subject));
        HtmlBody = Require(htmlBody, 50_000, nameof(htmlBody));
        PlainTextBody = Require(plainTextBody, 20_000, nameof(plainTextBody));
        MaxAttempts =
            maxAttempts > 0
                ? maxAttempts
                : throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        Status = status;
        SkipReason = skipReason;
        ApplyContext(context);
        NextAttemptAt = DateTimeOffset.UtcNow;
    }

    public static EmailOutboxMessage CreatePending(
        string deduplicationKey,
        string recipient,
        string subject,
        string htmlBody,
        string plainTextBody,
        int maxAttempts,
        EmailDeliveryMessageContext? context = null
    ) =>
        new(
            deduplicationKey,
            recipient,
            subject,
            htmlBody,
            plainTextBody,
            maxAttempts,
            EmailDeliveryStatus.Pending,
            null,
            context
        );

    public static EmailOutboxMessage CreateSkipped(
        string deduplicationKey,
        string skipReason,
        EmailDeliveryMessageContext? context = null
    ) =>
        new(
            deduplicationKey,
            null,
            "Correo no enviado",
            "<p>No se envió correo porque el huésped titular no tiene un email principal activo.</p>",
            "No se envió correo porque el huésped titular no tiene un email principal activo.",
            1,
            EmailDeliveryStatus.Skipped,
            Require(skipReason, 100, nameof(skipReason)),
            context
        );

    public void BeginSending(DateTimeOffset now)
    {
        if (Status is not (EmailDeliveryStatus.Pending or EmailDeliveryStatus.RetryScheduled))
            throw new InvalidOperationException(
                $"No se puede enviar un correo en estado {Status}."
            );

        Status = EmailDeliveryStatus.Sending;
        AttemptCount++;
        LastAttemptAt = now;
        LastError = null;
        LastErrorCode = null;
        TouchUpdatedAt(now);
    }

    /// <summary>
    /// Reclama la entrega para un worker. El claim debe persistirse antes de llamar a SMTP.
    /// </summary>
    public void Claim(Guid leaseId, string workerId, DateTimeOffset now, DateTimeOffset lockedUntil)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerId);
        if (leaseId == Guid.Empty)
            throw new ArgumentOutOfRangeException(nameof(leaseId));
        if (lockedUntil <= now)
            throw new ArgumentOutOfRangeException(nameof(lockedUntil));

        BeginSending(now);
        LeaseId = leaseId;
        LockedBy = Require(workerId, 128, nameof(workerId));
        LockedUntil = lockedUntil;
        TouchUpdatedAt(now);
    }

    public void MarkSent(DateTimeOffset now)
    {
        if (Status != EmailDeliveryStatus.Sending)
            throw new InvalidOperationException(
                $"No se puede marcar enviado un correo en estado {Status}."
            );

        Status = EmailDeliveryStatus.Sent;
        SentAt = now;
        LastError = null;
        LastErrorCode = null;
        ClearLease();
        TouchUpdatedAt(now);
    }

    public void MarkSent(Guid leaseId, DateTimeOffset now)
    {
        EnsureLease(leaseId);
        MarkSent(now);
    }

    public void RegisterFailure(
        DateTimeOffset now,
        DateTimeOffset nextAttemptAt,
        string error,
        string? errorCode = null
    )
    {
        if (Status != EmailDeliveryStatus.Sending)
            throw new InvalidOperationException(
                $"No se puede registrar fallo para un correo en estado {Status}."
            );

        LastError = Require(error, 1_000, nameof(error));
        LastErrorCode = NormalizeOptional(errorCode, 100, nameof(errorCode));
        if (AttemptCount >= MaxAttempts)
        {
            Status = EmailDeliveryStatus.Failed;
        }
        else
        {
            Status = EmailDeliveryStatus.RetryScheduled;
            NextAttemptAt = nextAttemptAt;
        }

        ClearLease();
        TouchUpdatedAt(now);
    }

    public void RegisterFailure(
        Guid leaseId,
        DateTimeOffset now,
        DateTimeOffset nextAttemptAt,
        string error,
        bool permanent,
        string? errorCode = null
    )
    {
        EnsureLease(leaseId);
        if (permanent)
        {
            LastError = Require(error, 1_000, nameof(error));
            LastErrorCode = NormalizeOptional(errorCode, 100, nameof(errorCode));
            Status = EmailDeliveryStatus.Failed;
            ClearLease();
            TouchUpdatedAt(now);
            return;
        }

        RegisterFailure(now, nextAttemptAt, error, errorCode);
    }

    public void RecoverInterruptedSending(DateTimeOffset now)
    {
        if (Status != EmailDeliveryStatus.Sending)
            return;

        LastError = "El proceso de entrega se interrumpió antes de completarse.";
        LastErrorCode = "DELIVERY_INTERRUPTED";
        if (AttemptCount >= MaxAttempts)
            Status = EmailDeliveryStatus.Failed;
        else
        {
            Status = EmailDeliveryStatus.RetryScheduled;
            NextAttemptAt = now;
        }

        ClearLease();
        TouchUpdatedAt(now);
    }

    public void RecoverExpiredLease(DateTimeOffset now, DateTimeOffset nextAttemptAt)
    {
        if (Status != EmailDeliveryStatus.Sending)
            return;

        LastError = "El lease de entrega venció antes de completarse.";
        LastErrorCode = "LEASE_EXPIRED";
        if (AttemptCount >= MaxAttempts)
            Status = EmailDeliveryStatus.Failed;
        else
        {
            Status = EmailDeliveryStatus.RetryScheduled;
            NextAttemptAt = nextAttemptAt;
        }

        ClearLease();
        TouchUpdatedAt(now);
    }

    /// <summary>
    /// Rehabilita exactamente un intento adicional después de un fallo terminal. No invoca SMTP.
    /// </summary>
    public void ScheduleManualRetry(DateTimeOffset now, ActorSnapshot actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (Status != EmailDeliveryStatus.Failed)
            throw new InvalidOperationException("Solo se pueden reintentar correos fallidos.");
        if (string.IsNullOrWhiteSpace(Recipient))
            throw new InvalidOperationException(
                "No se puede reintentar un correo sin destinatario."
            );

        MaxAttempts = Math.Max(MaxAttempts, AttemptCount + 1);
        ManualRetryCount++;
        LastManualRetryAt = now;
        LastManualRetryActor = actor;
        Status = EmailDeliveryStatus.RetryScheduled;
        NextAttemptAt = now;
        ClearLease();
        TouchUpdatedAt(now);
    }

    private void EnsureLease(Guid leaseId)
    {
        if (leaseId == Guid.Empty || LeaseId != leaseId)
            throw new InvalidOperationException(
                "El lease de entrega ya no pertenece a este worker."
            );
    }

    private void ClearLease()
    {
        LeaseId = null;
        LockedUntil = null;
        LockedBy = null;
    }

    private void ApplyContext(EmailDeliveryMessageContext? context)
    {
        if (context is null)
            return;

        BranchId =
            context.BranchId == Guid.Empty
                ? throw new ArgumentOutOfRangeException(nameof(context), "BranchId es requerido.")
                : context.BranchId;
        RelatedEntityId =
            context.RelatedEntityId == Guid.Empty
                ? throw new ArgumentOutOfRangeException(
                    nameof(context),
                    "RelatedEntityId es requerido."
                )
                : context.RelatedEntityId;
        MessageTypeCode = Require(context.MessageTypeCode, 80, nameof(context.MessageTypeCode));
        MessageTypeLabel = Require(context.MessageTypeLabel, 120, nameof(context.MessageTypeLabel));
        RelatedEntityType = Require(
            context.RelatedEntityType,
            80,
            nameof(context.RelatedEntityType)
        );
    }

    private static string Require(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"No puede superar {maxLength} caracteres."
            );
        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName) =>
        string.IsNullOrWhiteSpace(value) ? null : Require(value, maxLength, parameterName);
}

/// <summary>Contexto de operación aportado por el productor, sin acoplar EmailDelivery a su dominio.</summary>
public sealed record EmailDeliveryMessageContext(
    Guid BranchId,
    string MessageTypeCode,
    string MessageTypeLabel,
    string RelatedEntityType,
    Guid RelatedEntityId
);
