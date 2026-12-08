using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Value object for ContributorStatus enum. Labels match SUNAT "Estado del Contribuyente".
/// </summary>
public record ContributorStatusInfo : IEnumValueObject<ContributorStatus>
{
    public required ContributorStatus Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private ContributorStatusInfo(ContributorStatus value, WordForms label, string code)
    {
        Value = value;
        Label = label;
        Code = code;
    }

    private static readonly Dictionary<ContributorStatus, ContributorStatusInfo> Items = new()
    {
        [ContributorStatus.Active] = new(
            ContributorStatus.Active,
            new WordForms("Activo") { Plural = "Activos", Adjective = "Activo" },
            "ACTIVO"
        ),
        [ContributorStatus.TemporarySuspension] = new(
            ContributorStatus.TemporarySuspension,
            new WordForms("Suspensión Temporal"),
            "SUSPENSION_TEMPORAL"
        ),
        [ContributorStatus.TerminationByOffice] = new(
            ContributorStatus.TerminationByOffice,
            new WordForms("Baja de Oficio"),
            "BAJA_DE_OFICIO"
        ),
        [ContributorStatus.ProvisionalTermination] = new(
            ContributorStatus.ProvisionalTermination,
            new WordForms("Baja Provisional"),
            "BAJA_PROVISIONAL"
        ),
        [ContributorStatus.DefinitiveTermination] = new(
            ContributorStatus.DefinitiveTermination,
            new WordForms("Baja Definitiva"),
            "BAJA_DEFINITIVA"
        ),
    };

    public static ContributorStatusInfo From(ContributorStatus value) => Items[value];

    public static IReadOnlyCollection<ContributorStatusInfo> All => Items.Values;
}
