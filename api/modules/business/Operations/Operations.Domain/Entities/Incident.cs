using Operations.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Operations.Domain.Entities;

/// <summary>
/// El libro de reclamaciones interno: un imprevisto operativo (retraso, no-show, queja, clima) y,
/// si la agencia tuvo que gastar para resolverlo, cuánto costó de verdad (<see cref="IncidentCost"/>).
/// Siempre cuelga de una reserva — <see cref="DepartureId"/>/<see cref="PassengerId"/> son
/// contexto adicional opcional, nunca reemplazan a <see cref="BookingId"/>: incluso un problema de
/// toda la salida (el guía no llegó) necesita reportarse contra alguna reserva concreta, porque el
/// costo oculto termina afectando la rentabilidad de esa venta.
/// </summary>
public sealed class Incident : AggregateRoot
{
    public static class Statuses
    {
        public const string Open = "OPEN";
        public const string InProgress = "IN_PROGRESS";
        public const string Resolved = "RESOLVED";
        public const string Closed = "CLOSED";
    }

    public static readonly string[] AllowedStatuses =
    [
        Statuses.Open,
        Statuses.InProgress,
        Statuses.Resolved,
        Statuses.Closed,
    ];

    private static readonly string[] StatusesRequiringActionTaken =
    [
        Statuses.Resolved,
        Statuses.Closed,
    ];

    public const int DescriptionMaxLength = 2000;
    public const int ActionTakenMaxLength = 2000;
    public const int ResponsiblePersonMaxLength = 255;

    public Guid BookingId { get; private set; }
    public Sales.Domain.Entities.Booking Booking { get; private set; } = null!;
    public Guid? DepartureId { get; private set; }
    public Guid? PassengerId { get; private set; }
    public Passengers.Domain.Entities.Passenger? Passenger { get; private set; }

    public IncidentType IncidentType { get; private set; }
    public string Description { get; private set; } = null!;
    public DateTimeOffset IncidentDate { get; private set; }
    public string Status { get; private set; } = Statuses.Open;
    public string? ActionTaken { get; private set; }
    public decimal? IncidentCost { get; private set; }
    public string Currency { get; private set; } = "PEN";
    public string? ResponsiblePerson { get; private set; }

    private Incident() { }

    public Incident(
        Guid bookingId,
        Guid? departureId,
        Guid? passengerId,
        IncidentType incidentType,
        string description,
        decimal? incidentCost,
        string? currency,
        string? responsiblePerson
    )
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(description),
            "La descripción es obligatoria."
        );
        ValidateCost(incidentCost);

        BookingId = bookingId;
        DepartureId = departureId;
        PassengerId = passengerId;
        IncidentType = incidentType;
        Description = description.Trim();
        IncidentDate = DateTimeOffset.UtcNow;
        Status = Statuses.Open;
        Currency = NormalizeCurrency(currency);
        IncidentCost = incidentCost;
        ResponsiblePerson = NormalizeOptional(responsiblePerson, ResponsiblePersonMaxLength);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Único punto de cambio de status. Cerrar o resolver exige <paramref name="actionTaken"/>: un
    /// incidente que se da por resuelto sin decir qué se hizo no sirve para nadie que lo revise
    /// después. El costo se puede completar en cualquier transición porque muchas veces recién se
    /// sabe cuánto costó el imprevisto cuando ya se resolvió.
    /// </summary>
    public void ChangeStatus(
        string status,
        string? actionTaken = null,
        decimal? incidentCost = null,
        string? currency = null
    )
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(status), "El estado es obligatorio.");
        var normalized = status.Trim();
        DomainException.ThrowIf(
            !AllowedStatuses.Contains(normalized, StringComparer.Ordinal),
            $"El estado '{normalized}' no es válido. Valores permitidos: {string.Join(", ", AllowedStatuses)}."
        );

        if (StatusesRequiringActionTaken.Contains(normalized, StringComparer.Ordinal))
            DomainException.ThrowIf(
                string.IsNullOrWhiteSpace(actionTaken),
                "Resolver o cerrar un incidente exige indicar la acción tomada."
            );

        if (!string.IsNullOrWhiteSpace(actionTaken))
            ActionTaken = actionTaken.Trim();

        if (incidentCost is not null)
        {
            ValidateCost(incidentCost);
            IncidentCost = incidentCost;
            if (currency is not null)
                Currency = NormalizeCurrency(currency);
        }

        Status = normalized;
        TouchUpdatedAt();
    }

    private static void ValidateCost(decimal? incidentCost) =>
        DomainException.ThrowIf(
            incidentCost is < 0,
            "El costo del incidente no puede ser negativo."
        );

    private static string NormalizeCurrency(string? currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return "PEN";
        DomainException.ThrowIf(
            currency.Trim().Length != 3,
            "La moneda debe ser un código ISO de 3 letras."
        );
        return currency.Trim().ToUpperInvariant();
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        DomainException.ThrowIf(
            trimmed.Length > maxLength,
            $"El texto no puede superar {maxLength} caracteres."
        );
        return trimmed;
    }
}
