using System.Text.RegularExpressions;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Suppliers.Domain.Entities;

/// <summary>Categoría de proveedor (hotel, guía, transporte…). Id Guid viene de AggregateRoot.</summary>
public sealed class SupplierCategory : AggregateRoot
{
    private static readonly Regex ColorHexPattern = new(
        "^#[0-9A-Fa-f]{6}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public string Name { get; private set; } = null!;
    public string? ColorHex { get; private set; }

    private SupplierCategory() { }

    public SupplierCategory(string name, string? colorHex = null)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(name), "El nombre es obligatorio.");

        Name = name.Trim();
        ColorHex = NormalizeColorHex(colorHex);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string name, string? colorHex)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(name), "El nombre es obligatorio.");

        Name = name.Trim();
        ColorHex = NormalizeColorHex(colorHex);
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    public static string? NormalizeColorHex(string? colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
            return null;

        var normalized = colorHex.Trim().ToUpperInvariant();
        DomainException.ThrowIf(
            !ColorHexPattern.IsMatch(normalized),
            "El color debe tener formato #RRGGBB."
        );
        return normalized;
    }
}
