using Sales.Domain.Events;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Paquete cotizado: cabecera con cliente, vendedor, idioma, moneda principal y fecha tentativa
/// de viaje. Los tours van en las líneas (<see cref="BookingItem"/>), no acá: un paquete puede
/// cotizar varios. <see cref="MainCurrency"/> es snapshot (código ISO plano, sin FK) — si la
/// moneda cambia después, la cotización histórica no se mueve; el tipo de cambio se congela por
/// línea. Sin Delete físico: el ciclo de vida termina en <see cref="StatusCancelled"/>.
/// </summary>
public sealed class Booking : AggregateRoot
{
    public const string StatusQuote = "QUOTE";
    public const string StatusConfirmed = "CONFIRMED";
    public const string StatusCancelled = "CANCELLED";
    public const int NameMaxLength = 200;

    public static readonly string[] AllowedStatuses =
    [
        StatusQuote,
        StatusConfirmed,
        StatusCancelled,
    ];

    public string Code { get; private set; } = null!;

    /// <summary>
    /// Nombre del paquete. Lo escribe el asesor (<see cref="NameIsCustom"/>) o se arma con los
    /// nombres de los tours de las líneas; mientras no hay líneas es el código.
    /// </summary>
    public string Name { get; private set; } = null!;
    public bool NameIsCustom { get; private set; }

    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public Guid SellerId { get; private set; }
    public Seller Seller { get; private set; } = null!;
    public Guid LanguageId { get; private set; }
    public Catalog.Domain.Entities.Language Language { get; private set; } = null!;

    /// <summary>Tentativa mientras es cotización; obligatoria y definitiva al confirmar.</summary>
    public DateOnly? TravelDate { get; private set; }
    public string MainCurrency { get; private set; } = null!;

    /// <summary>
    /// PAX rector: total de viajeros del paquete. Rige los cálculos de las líneas; una línea puede
    /// llevar menos pax, y si lo excede se avisa (no se bloquea). Se revalida al cambiarlo.
    /// </summary>
    public int PaxCount { get; private set; }
    public string Status { get; private set; } = StatusQuote;
    public decimal TotalAmount { get; private set; }

    public bool CanEdit => Status == StatusQuote;

    private Booking() { }

    public Booking(
        string code,
        Guid customerId,
        Guid sellerId,
        Guid languageId,
        string mainCurrency,
        int paxCount,
        string? name = null,
        DateOnly? travelDate = null
    )
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(code), "El código es obligatorio.");
        ValidateReferences(customerId, sellerId, languageId);
        ValidateCurrency(mainCurrency);
        ValidatePaxCount(paxCount);

        Code = code.Trim();
        CustomerId = customerId;
        SellerId = sellerId;
        LanguageId = languageId;
        TravelDate = travelDate;
        MainCurrency = mainCurrency.Trim().ToUpperInvariant();
        PaxCount = paxCount;
        Status = StatusQuote;
        TotalAmount = 0;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(name))
            Name = Code;
        else
            Rename(name);
    }

    public void Update(Guid customerId, Guid languageId, string mainCurrency, DateOnly? travelDate)
    {
        DomainException.ThrowIf(
            !CanEdit,
            "Solo se puede editar una cotización que esté en estado Cotización."
        );
        ValidateReferences(customerId, SellerId, languageId);
        ValidateCurrency(mainCurrency);

        CustomerId = customerId;
        LanguageId = languageId;
        TravelDate = travelDate;
        MainCurrency = mainCurrency.Trim().ToUpperInvariant();
        TouchUpdatedAt();
    }

    /// <summary>El asesor pone nombre: a partir de acá las líneas no lo regeneran.</summary>
    public void Rename(string name)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(name),
            "El nombre del paquete es obligatorio."
        );
        var trimmed = name.Trim();
        DomainException.ThrowIf(
            trimmed.Length > NameMaxLength,
            $"El nombre del paquete no puede superar {NameMaxLength} caracteres."
        );
        Name = trimmed;
        NameIsCustom = true;
        TouchUpdatedAt();
    }

    /// <summary>Vuelve al nombre automático; la próxima <see cref="SetGeneratedName"/> lo pisa.</summary>
    public void ClearCustomName()
    {
        NameIsCustom = false;
        TouchUpdatedAt();
    }

    /// <summary>
    /// Nombre armado desde las líneas ("Cusco + Arequipa"). No pisa uno escrito a mano. Vacío
    /// (sin líneas) vuelve al código, para que el nombre nunca quede en blanco.
    /// </summary>
    public void SetGeneratedName(string? generated)
    {
        if (NameIsCustom)
            return;
        var trimmed = generated?.Trim();
        Name =
            string.IsNullOrEmpty(trimmed) ? Code
            : trimmed.Length > NameMaxLength ? trimmed[..NameMaxLength]
            : trimmed;
        TouchUpdatedAt();
    }

    public void SetTravelDate(DateOnly? travelDate)
    {
        DomainException.ThrowIf(
            !CanEdit,
            "Solo se puede cambiar la fecha de una cotización en estado Cotización."
        );
        TravelDate = travelDate;
        TouchUpdatedAt();
    }

    /// <summary>
    /// Cambia el PAX rector. No toca las líneas: las que queden por encima se detectan con
    /// <see cref="CheckPaxOverflows"/> para avisar, no para bloquear.
    /// </summary>
    public void SetPaxCount(int paxCount)
    {
        DomainException.ThrowIf(
            !CanEdit,
            "Solo se puede cambiar el PAX de una cotización en estado Cotización."
        );
        ValidatePaxCount(paxCount);
        PaxCount = paxCount;
        TouchUpdatedAt();
    }

    /// <summary>Ids de líneas cuya cantidad excede el PAX rector (para avisar, no bloquear).</summary>
    public IReadOnlyList<Guid> CheckPaxOverflows(IEnumerable<(Guid ItemId, int Quantity)> lines) =>
        lines.Where(x => x.Quantity > PaxCount).Select(x => x.ItemId).ToList();

    /// <param name="hasTourLine">
    /// Si el paquete tiene al menos una línea de tour. Lo decide el handler porque las líneas
    /// no se cargan en el agregado; un paquete sólo de extras no se puede vender.
    /// </param>
    public void Confirm(bool hasTourLine)
    {
        DomainException.ThrowIf(
            !CanEdit,
            "Solo se puede confirmar una cotización que esté en estado Cotización."
        );
        DomainException.ThrowIf(
            TravelDate is null,
            "La fecha de viaje es obligatoria para confirmar."
        );
        DomainException.ThrowIf(!hasTourLine, "No se puede confirmar un paquete sin ningún tour.");
        Status = StatusConfirmed;
        TouchUpdatedAt();
        AddDomainEvent(new BookingConfirmedEvent(Id));
    }

    public void Cancel()
    {
        DomainException.ThrowIf(Status == StatusCancelled, "Esta reserva ya está cancelada.");
        Status = StatusCancelled;
        TouchUpdatedAt();
        AddDomainEvent(new BookingCancelledEvent(Id));
    }

    /// <summary>
    /// Revierte una confirmación: vuelve a cotización editable. El <paramref name="reversalAuditId"/>
    /// es el Id de la fila de auditoría que el handler ya creó (los Guid se generan en cliente, así
    /// el evento pre-commit sale completo al guardar). La cascada la hace el handler, no el agregado.
    /// </summary>
    public void RevertToQuote(Guid reversalAuditId)
    {
        DomainException.ThrowIf(
            Status != StatusConfirmed,
            "Solo se puede revertir una reserva que esté confirmada."
        );
        DomainException.ThrowIf(
            reversalAuditId == Guid.Empty,
            "La auditoría de la reversión es obligatoria."
        );
        Status = StatusQuote;
        TouchUpdatedAt();
        AddDomainEvent(new BookingConfirmationReversedEvent(Id, reversalAuditId));
    }

    /// <summary>Revive una cancelada a cotización editable. Lo anulado no revive solo.</summary>
    public void Revive()
    {
        DomainException.ThrowIf(
            Status != StatusCancelled,
            "Solo se puede revivir una reserva que esté cancelada."
        );
        Status = StatusQuote;
        TouchUpdatedAt();
    }

    public void RecalculateTotal(decimal totalAmount)
    {
        DomainException.ThrowIf(totalAmount < 0, "El total no puede ser negativo.");

        // Cruzar de cero a positivo es lo que convierte la reserva en algo cobrable. Se avisa sólo
        // en ese cruce: si el total vuelve a cero y sube de nuevo, la cuenta por cobrar ya existe.
        var becameChargeable = TotalAmount == 0 && totalAmount > 0;

        TotalAmount = totalAmount;
        TouchUpdatedAt();

        if (becameChargeable)
            AddDomainEvent(new BookingBecameChargeableEvent(Id, CustomerId, totalAmount));
    }

    private static void ValidateReferences(Guid customerId, Guid sellerId, Guid languageId)
    {
        DomainException.ThrowIf(customerId == Guid.Empty, "El cliente es obligatorio.");
        DomainException.ThrowIf(sellerId == Guid.Empty, "El vendedor es obligatorio.");
        DomainException.ThrowIf(languageId == Guid.Empty, "El idioma es obligatorio.");
    }

    private static void ValidateCurrency(string mainCurrency) =>
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(mainCurrency) || mainCurrency.Trim().Length != 3,
            "La moneda principal debe ser un código ISO de 3 letras."
        );

    private static void ValidatePaxCount(int paxCount) =>
        DomainException.ThrowIf(paxCount <= 0, "El PAX debe ser mayor a 0.");
}
