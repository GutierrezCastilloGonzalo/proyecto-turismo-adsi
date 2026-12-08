using System.Text.Json;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Rastro append-only de TODA transición de estado de una reserva (confirmar, cancelar, revertir,
/// revivir). Sin update ni delete por construcción: sólo se crea vía <see cref="Record"/>.
/// </summary>
public sealed class BookingStatusTransition : AggregateRoot
{
    public const int DetailMaxLength = 1000;

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;
    public string FromStatus { get; private set; } = null!;
    public string ToStatus { get; private set; } = null!;
    public Guid? ReasonId { get; private set; }
    public ReversalReason? Reason { get; private set; }
    public string? Detail { get; private set; }
    public Guid CreatedByAccountId { get; private set; }

    /// <summary>
    /// Foto de la cascada (conteos anulados, requiresManualRefund). JSON libre para no atar el
    /// esquema a cada caso futuro.
    /// </summary>
    public string? SnapshotJson { get; private set; }

    private BookingStatusTransition() { }

    private BookingStatusTransition(
        Guid bookingId,
        string fromStatus,
        string toStatus,
        Guid? reasonId,
        string? detail,
        Guid createdByAccountId,
        string? snapshotJson
    )
    {
        BookingId = bookingId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ReasonId = reasonId;
        Detail = detail;
        CreatedByAccountId = createdByAccountId;
        SnapshotJson = snapshotJson;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Fusiona datos al snapshot (la cascada lo enriquece en la misma transacción). Append-only:
    /// nunca quita claves, sólo agrega o pisa las suyas.
    /// </summary>
    public void AppendSnapshot(IReadOnlyDictionary<string, object> values)
    {
        var merged = string.IsNullOrWhiteSpace(SnapshotJson)
            ? new Dictionary<string, object>()
            : JsonSerializer.Deserialize<Dictionary<string, object>>(SnapshotJson)
                ?? new Dictionary<string, object>();
        foreach (var (key, value) in values)
            merged[key] = value;
        SnapshotJson = JsonSerializer.Serialize(merged);
        TouchUpdatedAt();
    }

    public static BookingStatusTransition Record(
        Guid bookingId,
        string fromStatus,
        string toStatus,
        Guid createdByAccountId,
        Guid? reasonId = null,
        string? detail = null,
        string? snapshotJson = null
    )
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(fromStatus),
            "El estado origen es obligatorio."
        );
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(toStatus),
            "El estado destino es obligatorio."
        );
        DomainException.ThrowIf(
            string.Equals(fromStatus.Trim(), toStatus.Trim(), StringComparison.OrdinalIgnoreCase),
            "El estado origen y destino no pueden ser el mismo."
        );
        DomainException.ThrowIf(
            createdByAccountId == Guid.Empty,
            "Quién hizo la transición es obligatorio."
        );
        var trimmedDetail = detail?.Trim();
        DomainException.ThrowIf(
            trimmedDetail is not null && trimmedDetail.Length > DetailMaxLength,
            $"El detalle no puede superar {DetailMaxLength} caracteres."
        );

        return new BookingStatusTransition(
            bookingId,
            fromStatus.Trim().ToUpperInvariant(),
            toStatus.Trim().ToUpperInvariant(),
            reasonId == Guid.Empty ? null : reasonId,
            string.IsNullOrEmpty(trimmedDetail) ? null : trimmedDetail,
            createdByAccountId,
            string.IsNullOrWhiteSpace(snapshotJson) ? null : snapshotJson
        );
    }
}
