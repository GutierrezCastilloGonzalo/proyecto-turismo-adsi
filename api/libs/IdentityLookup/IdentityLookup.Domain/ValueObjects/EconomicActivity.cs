namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Actividad económica SUNAT (código CIIU + descripción).
/// SUNAT expone una actividad principal y varias secundarias por contribuyente.
/// </summary>
public record EconomicActivity(string Code, string Description, bool IsPrimary);
