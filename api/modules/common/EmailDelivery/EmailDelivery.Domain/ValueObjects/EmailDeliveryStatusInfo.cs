using EmailDelivery.Domain.Enums;
using Setup.Domain.ValueObjects;

namespace EmailDelivery.Domain.ValueObjects;

/// <summary>Fuente única de códigos y etiquetas públicas de los estados de entrega.</summary>
public sealed record EmailDeliveryStatusInfo : IEnumValueObject<EmailDeliveryStatus>
{
    public required EmailDeliveryStatus Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private EmailDeliveryStatusInfo(EmailDeliveryStatus value, string label, string code) =>
        (Value, Label, Code) = (value, new WordForms(label), code);

    private static readonly IReadOnlyDictionary<
        EmailDeliveryStatus,
        EmailDeliveryStatusInfo
    > Items = new Dictionary<EmailDeliveryStatus, EmailDeliveryStatusInfo>
    {
        [EmailDeliveryStatus.Pending] = new(EmailDeliveryStatus.Pending, "Pendiente", "PENDING"),
        [EmailDeliveryStatus.Sending] = new(EmailDeliveryStatus.Sending, "Enviando", "SENDING"),
        [EmailDeliveryStatus.RetryScheduled] = new(
            EmailDeliveryStatus.RetryScheduled,
            "Reintento programado",
            "RETRY_SCHEDULED"
        ),
        [EmailDeliveryStatus.Sent] = new(EmailDeliveryStatus.Sent, "Enviado", "SENT"),
        [EmailDeliveryStatus.Failed] = new(EmailDeliveryStatus.Failed, "Fallido", "FAILED"),
        [EmailDeliveryStatus.Skipped] = new(EmailDeliveryStatus.Skipped, "Omitido", "SKIPPED"),
    };

    public static EmailDeliveryStatusInfo From(EmailDeliveryStatus value) => Items[value];

    public static IReadOnlyCollection<EmailDeliveryStatusInfo> All => Items.Values.ToList();
}
