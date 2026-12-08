namespace Auth.Infrastructure.Options;

public sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";

    public string Email { get; set; } = "admin@tourism-hub.dev";
    public string Password { get; set; } = "ChangeMe-Demo1!";

    /// <summary>Ficha civil que se enlaza a la cuenta (opcional).</summary>
    public SeedPersonOptions Person { get; set; } = new();
}
