using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Value object for AccountingSystem enum. Labels match SUNAT "Sistema de Contabilidad".
/// </summary>
public record AccountingSystemInfo : IEnumValueObject<AccountingSystem>
{
    public required AccountingSystem Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private AccountingSystemInfo(AccountingSystem value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<AccountingSystem, AccountingSystemInfo> Items = new()
    {
        [AccountingSystem.Manual] = new(AccountingSystem.Manual, new WordForms("Manual"), "MANUAL"),
        [AccountingSystem.Mechanized] = new(
            AccountingSystem.Mechanized,
            new WordForms("Mecanizado"),
            "MECANIZADO"
        ),
        [AccountingSystem.Computerized] = new(
            AccountingSystem.Computerized,
            new WordForms("Computarizado"),
            "COMPUTARIZADO"
        ),
    };

    public static AccountingSystemInfo From(AccountingSystem value) => Items[value];

    public static IReadOnlyCollection<AccountingSystemInfo> All => Items.Values;
}
