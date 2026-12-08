using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Setup.Infrastructure.Configuration;

/// <summary>Helpers de persistencia jsonb (converter + comparer) para VOs/colecciones.</summary>
public static class Jsonb
{
    private static readonly JsonSerializerOptions O = CreateSerializerOptions();

    /// <summary>
    /// Crea las opciones compartidas para valores persistidos como <c>jsonb</c>.
    /// PostgreSQL no conserva el orden de las propiedades, incluido el discriminador
    /// polimórfico <c>$type</c> de System.Text.Json.
    /// </summary>
    public static JsonSerializerOptions CreateSerializerOptions() =>
        new() { AllowOutOfOrderMetadataProperties = true };

    public static ValueConverter<T, string> Conv<T>()
        where T : class =>
        new(v => JsonSerializer.Serialize(v, O), v => JsonSerializer.Deserialize<T>(v, O)!);

    public static ValueConverter<T?, string?> ConvN<T>()
        where T : class =>
        new(
            v => v == null ? null : JsonSerializer.Serialize(v, O),
            v => string.IsNullOrEmpty(v) ? null : JsonSerializer.Deserialize<T>(v, O)
        );

    public static ValueComparer<T> Cmp<T>()
        where T : class =>
        new(
            (a, b) => JsonSerializer.Serialize(a, O) == JsonSerializer.Serialize(b, O),
            v => v == null ? 0 : JsonSerializer.Serialize(v, O).GetHashCode(),
            v => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, O), O)!
        );

    public static ValueComparer<T?> CmpN<T>()
        where T : class =>
        new(
            (a, b) => JsonSerializer.Serialize(a, O) == JsonSerializer.Serialize(b, O),
            v => v == null ? 0 : JsonSerializer.Serialize(v, O).GetHashCode(),
            v => v == null ? null : JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, O), O)
        );
}
