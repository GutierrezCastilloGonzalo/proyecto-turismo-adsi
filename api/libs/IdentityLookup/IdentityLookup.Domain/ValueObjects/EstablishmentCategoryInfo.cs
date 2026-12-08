using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

public record EstablishmentCategoryInfo : IEnumValueObject<EstablishmentCategory>
{
    public required EstablishmentCategory Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private EstablishmentCategoryInfo(EstablishmentCategory value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<EstablishmentCategory, EstablishmentCategoryInfo> Items =
        new()
        {
            [EstablishmentCategory.FiscalDomicile] = new(
                EstablishmentCategory.FiscalDomicile,
                new WordForms("Domicilio fiscal"),
                "FISCAL"
            ),
            [EstablishmentCategory.AnnexEstablishment] = new(
                EstablishmentCategory.AnnexEstablishment,
                new WordForms("Establecimiento anexo"),
                "ANNEX"
            ),
        };

    public static EstablishmentCategoryInfo From(EstablishmentCategory value) => Items[value];

    public static IReadOnlyCollection<EstablishmentCategoryInfo> All => Items.Values;
}
