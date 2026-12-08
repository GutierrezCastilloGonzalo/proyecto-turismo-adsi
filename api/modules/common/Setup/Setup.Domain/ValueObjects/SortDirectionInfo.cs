using Setup.Domain.Pagination;

namespace Setup.Domain.ValueObjects;

public record SortDirectionInfo : IEnumValueObject<SortDirection>
{
    public required SortDirection Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public SortDirectionInfo(SortDirection value, WordForms label, string code) =>
        (Value, Label, Code) = (value, label, code);

    private static readonly Dictionary<SortDirection, SortDirectionInfo> Items = new()
    {
        [SortDirection.Asc] = new(SortDirection.Asc, new WordForms("Ascendente"), "ASC"),
        [SortDirection.Desc] = new(SortDirection.Desc, new WordForms("Descendente"), "DESC"),
    };

    public static SortDirectionInfo From(SortDirection value) => Items[value];

    public static IReadOnlyCollection<SortDirectionInfo> All => Items.Values;
}
