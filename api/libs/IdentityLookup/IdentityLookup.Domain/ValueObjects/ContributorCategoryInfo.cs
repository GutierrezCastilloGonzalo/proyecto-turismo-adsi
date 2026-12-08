using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

public record ContributorCategoryInfo : IEnumValueObject<ContributorCategory>
{
    public required ContributorCategory Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private ContributorCategoryInfo(ContributorCategory value, WordForms label, string code) =>
        (Value, Label, Code) = (value, label, code);

    private static readonly Dictionary<ContributorCategory, ContributorCategoryInfo> Items = new()
    {
        [ContributorCategory.NaturalPerson] = new(
            ContributorCategory.NaturalPerson,
            new WordForms("Persona natural"),
            "NATURAL_PERSON"
        ),
        [ContributorCategory.LegalEntity] = new(
            ContributorCategory.LegalEntity,
            new WordForms("Persona jurídica"),
            "LEGAL_ENTITY"
        ),
    };

    public static ContributorCategoryInfo From(ContributorCategory value) => Items[value];

    public static IReadOnlyCollection<ContributorCategoryInfo> All => Items.Values;
}
