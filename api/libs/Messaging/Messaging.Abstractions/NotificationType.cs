using Setup.Domain.ValueObjects;

namespace Messaging.Abstractions;

public enum NotificationType
{
    General,
    Mention,
    Approval,
}

public record NotificationTypeInfo : IEnumValueObject<NotificationType>
{
    public required NotificationType Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    private NotificationTypeInfo() { }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private NotificationTypeInfo(NotificationType value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<NotificationType, NotificationTypeInfo> Items = new()
    {
        [NotificationType.General] = new(NotificationType.General, new WordForms("General"), "GEN"),
        [NotificationType.Mention] = new(
            NotificationType.Mention,
            new WordForms("Mención") { Plural = "Menciones" },
            "MNT"
        ),
        [NotificationType.Approval] = new(
            NotificationType.Approval,
            new WordForms("Aprobación") { Plural = "Aprobaciones", Action = "Aprobar" },
            "APR"
        ),
    };

    public static NotificationTypeInfo From(NotificationType value) => Items[value];

    public static IReadOnlyCollection<NotificationTypeInfo> All => Items.Values;
}
