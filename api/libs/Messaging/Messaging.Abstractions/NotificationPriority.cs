using Setup.Domain.ValueObjects;

namespace Messaging.Abstractions;

public enum NotificationPriority
{
    Normal,
    High,
    Urgent,
}

public record NotificationPriorityInfo : IEnumValueObject<NotificationPriority>
{
    public required NotificationPriority Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    private NotificationPriorityInfo() { }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private NotificationPriorityInfo(NotificationPriority value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<NotificationPriority, NotificationPriorityInfo> Items = new()
    {
        [NotificationPriority.Normal] = new(
            NotificationPriority.Normal,
            new WordForms("Normal"),
            "NRM"
        ),
        [NotificationPriority.High] = new(NotificationPriority.High, new WordForms("Alta"), "HGH"),
        [NotificationPriority.Urgent] = new(
            NotificationPriority.Urgent,
            new WordForms("Urgente"),
            "URG"
        ),
    };

    public static NotificationPriorityInfo From(NotificationPriority value) => Items[value];

    public static IReadOnlyCollection<NotificationPriorityInfo> All => Items.Values;
}
