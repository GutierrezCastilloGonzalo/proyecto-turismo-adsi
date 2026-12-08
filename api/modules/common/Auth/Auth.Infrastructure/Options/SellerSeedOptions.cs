namespace Auth.Infrastructure.Options;

/// <summary>
/// Cuenta demo del rol Asesor. Con Email vacío solo se garantiza el rol, sin cuenta.
/// </summary>
public sealed class SellerSeedOptions
{
    public const string SectionName = "SellerSeed";

    public string? Email { get; set; }
    public string? Password { get; set; }

    /// <summary>Ficha civil que se enlaza a la cuenta (opcional).</summary>
    public SeedPersonOptions Person { get; set; } = new();
}
