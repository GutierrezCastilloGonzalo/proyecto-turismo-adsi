using Setup.Domain.Entities;

namespace Catalog.Domain.Entities;

/// <summary>
/// Destinos maestros para clasificar tours por lugar (Cusco, Valle Sagrado, Arequipa, etc.).
/// Catálogo plano, sin jerarquía por ahora.
/// Tabla puramente estructural: el nombre NO es columna, vive en i18n.entity_translations
/// (entity_type = 'Destination', field = 'name'), en todos los idiomas incluido el español.
/// Por eso no hay Update con parámetros: no hay nada estructural que actualizar.
/// </summary>
public sealed class Destination : AggregateRoot
{
    /// <summary>Constructor de EF. El de negocio es <see cref="Create"/>.</summary>
    private Destination() { }

    /// <summary>
    /// Factory en vez de constructor público: sin parámetros de negocio, la firma pública
    /// colisionaría con la privada que necesita EF.
    /// </summary>
    public static Destination Create() =>
        new()
        {
            IsActive = true,
            // Obligatorio: ningún interceptor sella CreatedAt (UpdatedAtStampInterceptor sólo
            // toca UpdatedAt en Modified). Sin esto queda en 0001-01-01 → -infinity en Postgres,
            // y rompe el orden por defecto del repositorio y los filtros DateFrom/DateTo.
            CreatedAt = DateTimeOffset.UtcNow,
        };

    /// <summary>Marca UpdatedAt cuando sólo cambió el texto, que vive fuera de esta tabla.</summary>
    public void Touch() => TouchUpdatedAt();

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
