using Sales.Domain.Entities;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Passengers.Domain.Entities;

/// <summary>
/// Quién viaja físicamente. Es la ficha nominativa que exigen las autoridades de turismo y los
/// ingresos a reservas naturales, y la que usa el guía de ruta en campo.
///
/// <para>
/// Cuelga directamente de la <b>reserva</b> y no de una línea individual: los mismos pasajeros
/// viajan en los tours de la reserva y consumen el cupo total (<c>PaxCount</c>). El pasajero no
/// tiene ninguna responsabilidad de cobro.
/// </para>
///
/// <para>
/// <b>Sólo el nombre es obligatorio.</b> El asesor anota nombres cuando el titular se los dicta y
/// completa los pasaportes días después; la venta y el cobro nunca esperan por esto.
/// </para>
/// </summary>
public sealed class Passenger : AggregateRoot
{
    public const int FullNameMaxLength = 255;
    public const int NationalityMaxLength = 50;
    public const int DocumentTypeMaxLength = 20;
    public const int DocumentNumberMaxLength = 50;
    public const int PickupLocationMaxLength = 255;
    public const int EmergencyContactNameMaxLength = 255;
    public const int EmergencyContactPhoneMaxLength = 50;

    /// <summary>La reserva a la que pertenece el pasajero.</summary>
    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    public string FullName { get; private set; } = null!;

    // Identidad: lo que hace falta para emitir un boleto o entrar a un parque.
    public string? Nationality { get; private set; }
    public string? DocumentType { get; private set; }
    public string? DocumentNumber { get; private set; }
    public DateOnly? BirthDate { get; private set; }

    // Logística: no cambia el precio, pero operaciones no lo puede pasar por alto.
    public string? PickupLocation { get; private set; }
    public string? DietaryRestrictions { get; private set; }
    public string? MedicalNotes { get; private set; }
    public string? EmergencyContactName { get; private set; }
    public string? EmergencyContactPhone { get; private set; }

    /// <summary>
    /// Si la ficha alcanza para un manifiesto. Es un cálculo, no una columna: guardarlo como estado
    /// obliga a mantenerlo sincronizado con los campos y se desfasa solo.
    /// </summary>
    /// <remarks>
    /// <b>No se traduce a SQL.</b> Se evalúa en memoria, así que no puede usarse dentro de una
    /// consulta de EF — filtrar por "pendientes" se hace comparando las columnas.
    /// </remarks>
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(FullName)
        && !string.IsNullOrWhiteSpace(Nationality)
        && !string.IsNullOrWhiteSpace(DocumentType)
        && !string.IsNullOrWhiteSpace(DocumentNumber)
        && BirthDate is not null;

    private Passenger() { }

    public Passenger(Guid bookingId, string fullName)
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        ValidateFullName(fullName);

        BookingId = bookingId;
        FullName = fullName.Trim();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Los datos del manifiesto. Todos opcionales salvo el nombre.</summary>
    public void UpdateIdentity(
        string fullName,
        string? nationality,
        string? documentType,
        string? documentNumber,
        DateOnly? birthDate
    )
    {
        ValidateFullName(fullName);
        ValidateLength(nationality, NationalityMaxLength, "La nacionalidad");
        ValidateLength(documentType, DocumentTypeMaxLength, "El tipo de documento");
        ValidateLength(documentNumber, DocumentNumberMaxLength, "El número de documento");
        ValidateDocumentPair(documentType, documentNumber);
        ValidateBirthDate(birthDate);

        FullName = fullName.Trim();
        Nationality = Normalize(nationality);
        DocumentType = Normalize(documentType);
        DocumentNumber = Normalize(documentNumber);
        BirthDate = birthDate;
        TouchUpdatedAt();
    }

    /// <summary>Lo que el guía necesita saber antes de salir.</summary>
    public void UpdateLogistics(
        string? pickupLocation,
        string? dietaryRestrictions,
        string? medicalNotes,
        string? emergencyContactName,
        string? emergencyContactPhone
    )
    {
        ValidateLength(pickupLocation, PickupLocationMaxLength, "El punto de recojo");
        ValidateLength(
            emergencyContactName,
            EmergencyContactNameMaxLength,
            "El contacto de emergencia"
        );
        ValidateLength(
            emergencyContactPhone,
            EmergencyContactPhoneMaxLength,
            "El teléfono de emergencia"
        );

        PickupLocation = Normalize(pickupLocation);
        DietaryRestrictions = Normalize(dietaryRestrictions);
        MedicalNotes = Normalize(medicalNotes);
        EmergencyContactName = Normalize(emergencyContactName);
        EmergencyContactPhone = Normalize(emergencyContactPhone);
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    private static void ValidateFullName(string fullName)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(fullName),
            "El nombre del pasajero es obligatorio."
        );
        DomainException.ThrowIf(
            fullName.Trim().Length > FullNameMaxLength,
            $"El nombre del pasajero no puede superar {FullNameMaxLength} caracteres."
        );
    }

    /// <summary>
    /// Un número sin tipo no sirve para emitir nada, y un tipo sin número tampoco. Van juntos o no
    /// van — es el mismo par que exige la base.
    /// </summary>
    private static void ValidateDocumentPair(string? documentType, string? documentNumber)
    {
        var hasType = !string.IsNullOrWhiteSpace(documentType);
        var hasNumber = !string.IsNullOrWhiteSpace(documentNumber);

        DomainException.ThrowIf(
            hasType != hasNumber,
            "El tipo y el número de documento se cargan juntos."
        );
    }

    private static void ValidateBirthDate(DateOnly? birthDate)
    {
        if (birthDate is not { } date)
            return;

        DomainException.ThrowIf(
            date > DateOnly.FromDateTime(DateTime.UtcNow.Date),
            "La fecha de nacimiento no puede ser futura."
        );
    }

    private static void ValidateLength(string? value, int maxLength, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        DomainException.ThrowIf(
            value.Trim().Length > maxLength,
            $"{label} no puede superar {maxLength} caracteres."
        );
    }

    /// <summary>Un campo en blanco se guarda como nulo: "" y null no son dos estados distintos.</summary>
    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
