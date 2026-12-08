namespace Auth.Infrastructure.Options;

/// <summary>
/// Ficha civil de una cuenta sembrada. Sin DocumentNumber no se crea persona: la cuenta
/// queda sin ficha y se completa desde Mi cuenta, como cualquier usuario.
/// </summary>
public sealed class SeedPersonOptions
{
    public string? FirstName { get; set; }
    public string? FirstLastName { get; set; }
    public string? SecondLastName { get; set; }

    /// <summary>DNI o PASSPORT.</summary>
    public string DocumentType { get; set; } = "DNI";
    public string? DocumentNumber { get; set; }

    public string HashPart() =>
        $"{FirstName}|{FirstLastName}|{SecondLastName}|{DocumentType}|{DocumentNumber}";
}
