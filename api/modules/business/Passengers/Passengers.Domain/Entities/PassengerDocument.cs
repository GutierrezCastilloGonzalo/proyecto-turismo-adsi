using Passengers.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Storage.Domain.ValueObjects;

namespace Passengers.Domain.Entities;

/// <summary>
/// Un documento de viaje del pasajero (pasaporte, DNI, carnet de estudiante, seguro). Los bytes
/// viven en Cloudflare R2 y la fila guarda la referencia (<see cref="File"/>, jsonb) más los
/// metadatos con los que se valida antes del viaje.
/// <para>
/// Sin límite de cantidad por pasajero: a diferencia de <c>TourImage</c>, acá cada tipo de
/// documento es libre de repetirse (p.ej. dos seguros de viaje distintos), así que no hay un tope
/// de negocio que hacer cumplir.
/// </para>
/// </summary>
public sealed class PassengerDocument : BaseEntity, IFileStorable
{
    public const int DocumentNumberMaxLength = 50;
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Ruta base en el bucket. El <c>{id}</c> lo sustituye <c>ResolveStoragePath</c> con el Guid
    /// que se le pasa a <c>UploadForEntityAsync</c> — acá el <b>PassengerId</b>, porque el scope
    /// más superficial de la bóveda es el pasajero. Ruta final:
    /// <c>passengers/{passengerId}/documents/{archivo}</c>.
    /// </summary>
    public static string StorageBasePath => "passengers/{id}/documents";

    public Guid PassengerId { get; private set; }
    public Passenger Passenger { get; private set; } = null!;

    public PassengerDocumentType DocumentType { get; private set; }
    public string? DocumentNumber { get; private set; }
    public DateOnly? ExpirationDate { get; private set; }

    [FileConfig(MaxSizeBytes = MaxFileSizeBytes, Presets = [ContentTypePreset.ImagesAndPdf])]
    public StoredFile File { get; private set; } = null!;

    private PassengerDocument() { }

    public PassengerDocument(
        Guid passengerId,
        PassengerDocumentType documentType,
        string? documentNumber,
        DateOnly? expirationDate,
        StoredFile file
    )
    {
        DomainException.ThrowIf(passengerId == Guid.Empty, "El pasajero es obligatorio.");
        ArgumentNullException.ThrowIfNull(file);
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(file.Url),
            "El documento no tiene una URL de almacenamiento."
        );
        ValidateDocumentNumber(documentNumber);

        PassengerId = passengerId;
        DocumentType = documentType;
        DocumentNumber = Normalize(documentNumber);
        ExpirationDate = expirationDate;
        File = file;
        IsActive = true;
        // Ningún interceptor sella CreatedAt en Add (UpdatedAtStampInterceptor sólo toca
        // UpdatedAt en Modified) — sin esto queda en 0001-01-01.
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateMetadata(
        PassengerDocumentType documentType,
        string? documentNumber,
        DateOnly? expirationDate
    )
    {
        ValidateDocumentNumber(documentNumber);

        DocumentType = documentType;
        DocumentNumber = Normalize(documentNumber);
        ExpirationDate = expirationDate;
        TouchUpdatedAt();
    }

    private static void ValidateDocumentNumber(string? documentNumber) =>
        DomainException.ThrowIf(
            documentNumber?.Trim().Length > DocumentNumberMaxLength,
            $"El número de documento no puede superar {DocumentNumberMaxLength} caracteres."
        );

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
