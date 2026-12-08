using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace I18n.Domain.Entities;

/// <summary>
/// Traducción polimórfica identificada por (EntityType, EntityId, Locale, Field).
/// Opt-in: sólo aplica a los tipos declarados en <see cref="Translatable.TranslatableRegistry"/>.
/// </summary>
public class EntityTranslation : BaseEntity
{
    /// <summary>Discriminador de la entidad dueña (p. ej. "Tour").</summary>
    public string EntityType { get; private set; } = null!;

    public Guid EntityId { get; private set; }

    /// <summary>
    /// Código ISO 639-1 / BCP 47. Debe coincidir carácter a carácter con
    /// <c>catalog.languages.code</c> (p. ej. "es", "en", "pt-BR").
    /// </summary>
    public string Locale { get; private set; } = null!;

    /// <summary>Campo traducido: name, description, title, name…</summary>
    public string Field { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private EntityTranslation() { }

    public EntityTranslation(
        string entityType,
        Guid entityId,
        string locale,
        string field,
        string value
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(locale);
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        DomainException.ThrowIf(entityId == Guid.Empty, "EntityId es requerido.");

        EntityType = entityType.Trim();
        EntityId = entityId;
        // El casing se conserva a propósito: 'pt-BR' debe seguir coincidiendo con catalog.languages.code.
        Locale = locale.Trim();
        Field = field.Trim();
        Value = value.Trim();
        IsActive = true;
        // Obligatorio: BaseEntityConfiguration sólo marca CreatedAt como IsRequired, sin
        // ValueGeneratedOnAdd, y ningún interceptor lo sella. Las 11 entidades del repo lo hacen
        // en su constructor. Sin esta línea CreatedAt queda en 0001-01-01 (-infinity en Postgres),
        // y rompe el orden por defecto del repositorio y los filtros DateFrom/DateTo.
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateValue(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }
}
