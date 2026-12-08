using Messaging.Abstractions;

namespace Notifications.Domain;

/// <summary>
/// Static notification categories for the Hospedaje domain.
/// </summary>
public static class NotificationCategories
{
    public static readonly NotificationCategory Reservations = new(
        "Reservations",
        new("Reserva") { Plural = "Reservas" }
    );

    public static readonly NotificationCategory Finance = new(
        "Finance",
        new("Finanza") { Plural = "Finanzas" }
    );

    public static readonly NotificationCategory Accounting = new(
        "Accounting",
        new("Contabilidad") { Plural = "Contabilidad" }
    );

    private static readonly Dictionary<string, NotificationCategory> ByCode = new()
    {
        [Reservations.Code] = Reservations,
        [Finance.Code] = Finance,
        [Accounting.Code] = Accounting,
    };

    public static NotificationCategory? FromCode(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var cat) ? cat : null;

    public static IReadOnlyCollection<NotificationCategory> All => ByCode.Values;
}
