using System.Diagnostics.CodeAnalysis;
using IdentityLookup.Domain.Enums;
using IdentityLookup.Domain.Exceptions;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// VO companion para <see cref="RucKind"/>. <see cref="Code"/> es el prefijo de 2 dígitos
/// que identifica al kind dentro del RUC. SSOT del mapping prefijo↔kind: el resto del
/// dominio debe usar <see cref="Parse"/>/<see cref="TryParse"/> en lugar de <c>StartsWith</c>.
/// </summary>
public record RucKindInfo : IEnumValueObject<RucKind>
{
    public required RucKind Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    /// <summary><c>true</c> para 10/15/17 (persona natural con RUC), <c>false</c> para 20.</summary>
    public required bool IsNatural { get; init; }

    [SetsRequiredMembers]
    private RucKindInfo(RucKind value, WordForms label, string code, bool isNatural)
    {
        Value = value;
        Label = label;
        Code = code;
        IsNatural = isNatural;
    }

    private static readonly Dictionary<RucKind, RucKindInfo> Items = new()
    {
        [RucKind.NaturalFromDni] = new(
            RucKind.NaturalFromDni,
            new WordForms("Persona natural (DNI)"),
            "10",
            isNatural: true
        ),
        [RucKind.NaturalForeignerCard] = new(
            RucKind.NaturalForeignerCard,
            new WordForms("Persona natural (Carné de Extranjería)"),
            "15",
            isNatural: true
        ),
        [RucKind.NaturalPassportOrPtp] = new(
            RucKind.NaturalPassportOrPtp,
            new WordForms("Persona natural (Pasaporte / PTP)"),
            "17",
            isNatural: true
        ),
        [RucKind.LegalEntity] = new(
            RucKind.LegalEntity,
            new WordForms("Persona jurídica"),
            "20",
            isNatural: false
        ),
    };

    private static readonly Dictionary<string, RucKindInfo> ByCode = Items.Values.ToDictionary(i =>
        i.Code
    );

    public static RucKindInfo From(RucKind value) => Items[value];

    public static IReadOnlyCollection<RucKindInfo> All => Items.Values;

    /// <summary>
    /// Parsea un RUC y devuelve su kind. Lanza <see cref="DomainException"/> si el RUC no es
    /// un string de 11 dígitos numéricos o si el prefijo no corresponde a ningún kind soportado.
    /// </summary>
    public static RucKindInfo Parse(string ruc)
    {
        if (!TryParse(ruc, out var info))
            throw new DomainException(
                $"RUC '{ruc}' inválido — debe tener 11 dígitos y empezar con 10/15/17/20."
            );
        return info;
    }

    /// <summary>Versión non-throwing: <c>true</c> + info si parsea, <c>false</c> en caso contrario.</summary>
    public static bool TryParse(string? ruc, [NotNullWhen(true)] out RucKindInfo? info)
    {
        info = null;
        if (string.IsNullOrWhiteSpace(ruc) || ruc.Length != 11)
            return false;
        for (var i = 0; i < ruc.Length; i++)
        {
            if (!char.IsDigit(ruc[i]))
                return false;
        }
        return ByCode.TryGetValue(ruc[..2], out info);
    }
}
