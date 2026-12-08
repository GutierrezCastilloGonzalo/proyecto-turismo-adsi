using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Value object for CpeEmissionSystem enum. Labels match SUNAT "Sistema de Emisión de Comprobante".
/// </summary>
public record CpeEmissionSystemInfo : IEnumValueObject<CpeEmissionSystem>
{
    public required CpeEmissionSystem Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private CpeEmissionSystemInfo(CpeEmissionSystem value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<CpeEmissionSystem, CpeEmissionSystemInfo> Items = new()
    {
        [CpeEmissionSystem.Manual] = new(
            CpeEmissionSystem.Manual,
            new WordForms("Manual"),
            "MANUAL"
        ),
        [CpeEmissionSystem.Mechanized] = new(
            CpeEmissionSystem.Mechanized,
            new WordForms("Mecanizado"),
            "MECANIZADO"
        ),
        [CpeEmissionSystem.Computerized] = new(
            CpeEmissionSystem.Computerized,
            new WordForms("Computarizado"),
            "COMPUTARIZADO"
        ),
    };

    public static CpeEmissionSystemInfo From(CpeEmissionSystem value) => Items[value];

    public static IReadOnlyCollection<CpeEmissionSystemInfo> All => Items.Values;
}
