using Setup.Domain.Entities;
using Setup.Domain.Exceptions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Storage.Domain.ValueObjects;

namespace Catalog.Domain.Entities;

/// <summary>
/// Una foto de la galería de un tour. Los bytes viven en Cloudflare R2 y la fila guarda la
/// referencia (<see cref="File"/>, jsonb) más los metadatos de presentación.
/// <para>
/// Fila puramente estructural, como <see cref="Itinerary"/>: el texto alternativo NO es una columna,
/// vive en i18n.entity_translations (entity_type = 'TourImage', campo 'altText'), en todos los
/// idiomas incluido el español. Por eso no hay <c>Update</c>: lo único editable de una imagen es su
/// alt, y lo escribe el handler vía IEntityTranslationSync. Reemplazar el archivo conservando
/// posición y portada está explícitamente fuera de alcance — reemplazar es borrar y subir.
/// </para>
/// </summary>
public sealed class TourImage : AggregateRoot, IFileStorable
{
    /// <summary>5 MB, el mismo tope que el avatar de una persona en el proyecto de origen.</summary>
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Tope de imágenes por tour. NO lo <b>aplica</b> <c>[FileConfig].MaxCount</c>: ese campo sólo
    /// lo hace cumplir <c>UploadManyForEntityAsync</c>, pensado para propiedades
    /// <c>List&lt;StoredFile&gt;</c> dentro de una entidad. Acá cada imagen es su propia fila, así
    /// que quien valida el tope es el handler con <c>CountByTourAsync</c>.
    /// <para>
    /// Igual se declara en el atributo, porque el atributo es además la fuente del catálogo que
    /// consume el frontend: sin eso el panel repite el 20 a mano y los dos números se separan sin
    /// que nada lo note. Declararlo no cambia nada en runtime — ningún camino de subida de una
    /// imagen de tour pasa por <c>ValidateCount</c>.
    /// </para>
    /// </summary>
    public const int MaxImagesPerTour = 20;

    /// <summary>
    /// Ruta base en el bucket. El <c>{id}</c> lo sustituye <c>ResolveStoragePath</c> con el
    /// <c>Guid</c> que se le pasa a <c>UploadForEntityAsync</c>, <b>sin</b> verificar que sea el id
    /// propio de la entidad: acá se le pasa el <b>TourId</b>, porque el scope más superficial de la
    /// galería es el tour. La ruta final queda <c>tours/{tourId}/images/{archivo}</c>.
    /// </summary>
    public static string StorageBasePath => "tours/{id}/images";

    public Guid TourId { get; private set; }
    public Tour Tour { get; private set; } = null!;

    public Guid? ItineraryId { get; private set; }
    public Itinerary? Itinerary { get; private set; }

    private readonly List<TourImageItinerary> _itineraries = [];
    public IReadOnlyCollection<TourImageItinerary> Itineraries => _itineraries.AsReadOnly();

    [FileConfig(
        MaxSizeBytes = MaxFileSizeBytes,
        Presets = [ContentTypePreset.Images],
        MaxCount = MaxImagesPerTour
    )]
    public StoredFile File { get; private set; } = null!;

    public bool IsCover { get; private set; }
    public int SortOrder { get; private set; }

    private TourImage() { }

    public TourImage(Guid tourId, StoredFile file, int sortOrder, Guid? itineraryId = null)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        ArgumentNullException.ThrowIfNull(file);
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(file.Url),
            "La imagen no tiene una URL de almacenamiento."
        );
        Validate(sortOrder);

        TourId = tourId;
        File = file;
        SortOrder = sortOrder;
        ItineraryId = itineraryId;
        if (itineraryId.HasValue)
        {
            _itineraries.Add(new TourImageItinerary(Id, itineraryId.Value));
        }
        // Nace sin ser portada: promoverla es decisión del handler, que es el único que sabe si el
        // tour ya tiene una.
        IsCover = false;
        IsActive = true;
        // Obligatorio: ningún interceptor sella CreatedAt (UpdatedAtStampInterceptor sólo toca
        // UpdatedAt en Modified). Sin esta línea queda en 0001-01-01 → -infinity en Postgres, y
        // rompe el desempate del orden por (SortOrder, CreatedAt).
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void AssignToItinerary(Guid? itineraryId)
    {
        if (itineraryId.HasValue)
        {
            AssignToItineraries([itineraryId.Value]);
        }
        else
        {
            AssignToItineraries([]);
        }
    }

    public void AssignToItineraries(IEnumerable<Guid> itineraryIds)
    {
        var targetSet = new HashSet<Guid>(itineraryIds);
        _itineraries.RemoveAll(x => !targetSet.Contains(x.ItineraryId));

        foreach (var id in targetSet)
        {
            if (!_itineraries.Any(x => x.ItineraryId == id))
            {
                _itineraries.Add(new TourImageItinerary(Id, id));
            }
        }

        ItineraryId = _itineraries.FirstOrDefault()?.ItineraryId;
        TouchUpdatedAt();
    }

    public void AddToItinerary(Guid itineraryId)
    {
        if (!_itineraries.Any(x => x.ItineraryId == itineraryId))
        {
            _itineraries.Add(new TourImageItinerary(Id, itineraryId));
            ItineraryId ??= itineraryId;
            TouchUpdatedAt();
        }
    }

    public void RemoveFromItinerary(Guid itineraryId)
    {
        var removed = _itineraries.RemoveAll(x => x.ItineraryId == itineraryId);
        if (removed > 0)
        {
            ItineraryId = _itineraries.FirstOrDefault()?.ItineraryId;
            TouchUpdatedAt();
        }
    }

    /// <summary>Idempotente, espejo de <c>Language.MarkAsDefault</c>.</summary>
    public void MarkAsCover()
    {
        if (IsCover)
            return;

        IsCover = true;
        TouchUpdatedAt();
    }

    /// <summary>Idempotente.</summary>
    public void ClearCover()
    {
        if (!IsCover)
            return;

        IsCover = false;
        TouchUpdatedAt();
    }

    public void MoveTo(int sortOrder)
    {
        Validate(sortOrder);

        if (SortOrder == sortOrder)
            return;

        SortOrder = sortOrder;
        TouchUpdatedAt();
    }

    private static void Validate(int sortOrder) =>
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");
}
