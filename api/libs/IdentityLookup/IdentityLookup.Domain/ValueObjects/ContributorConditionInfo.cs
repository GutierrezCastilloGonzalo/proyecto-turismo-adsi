using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Value object for ContributorCondition enum. Labels match SUNAT "Condición del Contribuyente".
/// </summary>
public record ContributorConditionInfo : IEnumValueObject<ContributorCondition>
{
    public required ContributorCondition Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private ContributorConditionInfo(ContributorCondition value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<ContributorCondition, ContributorConditionInfo> Items = new()
    {
        [ContributorCondition.Found] = new(
            ContributorCondition.Found,
            new WordForms("Habido"),
            "HABIDO"
        ),
        [ContributorCondition.NotLocated] = new(
            ContributorCondition.NotLocated,
            new WordForms("No Hallado"),
            "NO_HALLADO"
        ),
        [ContributorCondition.NotFound] = new(
            ContributorCondition.NotFound,
            new WordForms("No Habido"),
            "NO_HABIDO"
        ),
        [ContributorCondition.Pending] = new(
            ContributorCondition.Pending,
            new WordForms("Pendiente"),
            "PENDIENTE"
        ),
    };

    public static ContributorConditionInfo From(ContributorCondition value) => Items[value];

    public static IReadOnlyCollection<ContributorConditionInfo> All => Items.Values;
}
