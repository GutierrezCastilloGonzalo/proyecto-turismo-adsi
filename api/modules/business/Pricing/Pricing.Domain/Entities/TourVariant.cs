using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Combinación concreta y vendible de un tour ("Privado · Adulto · Extranjero · Doble"). Con el
/// modo <see cref="Enums.VariantCreationMode.Dynamic"/> la fila nace recién cuando alguien cotiza
/// esa combinación, así que la tabla guarda lo que el negocio realmente usó, no el producto
/// cartesiano de todos los ejes.
/// </summary>
public sealed class TourVariant : AggregateRoot
{
    /// <summary>Separador de la firma. No puede aparecer dentro de un Guid, así que no hay ambigüedad.</summary>
    private const char SignatureSeparator = '|';

    public const int SignatureMaxLength = 512;

    public Guid TourId { get; private set; }
    public Catalog.Domain.Entities.Tour Tour { get; private set; } = null!;

    /// <summary>
    /// Identidad de la combinación: los ids de <see cref="TourAttributeValue"/> ordenados. Existe
    /// porque un conjunto de filas hijas no se puede indexar como único — es lo que impide crear
    /// dos variantes con exactamente los mismos valores. Vacía = el tour no varía por nada y tiene
    /// una sola variante.
    /// </summary>
    public string CombinationSignature { get; private set; } = null!;

    private TourVariant() { }

    public TourVariant(Guid tourId, IReadOnlyCollection<Guid> tourAttributeValueIds)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");

        TourId = tourId;
        CombinationSignature = BuildSignature(tourAttributeValueIds);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Misma firma para el mismo conjunto de valores, sin importar el orden en que lleguen. La usa
    /// el get-or-create para saber si la combinación pedida ya existe antes de crearla.
    /// </summary>
    public static string BuildSignature(IReadOnlyCollection<Guid> tourAttributeValueIds)
    {
        DomainException.ThrowIf(
            tourAttributeValueIds.Any(id => id == Guid.Empty),
            "Una combinación no puede incluir un valor vacío."
        );
        DomainException.ThrowIf(
            tourAttributeValueIds.Distinct().Count() != tourAttributeValueIds.Count,
            "Una combinación no puede repetir el mismo valor."
        );

        var signature = string.Join(
            SignatureSeparator,
            tourAttributeValueIds.Order().Select(id => id.ToString("N"))
        );

        DomainException.ThrowIf(
            signature.Length > SignatureMaxLength,
            "La combinación tiene demasiados valores para este tour."
        );

        return signature;
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
