using Billing.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Storage.Domain.ValueObjects;

namespace Billing.Domain.Entities;

/// <summary>
/// Movimiento de dinero de un titular. Guarda las dos caras de la operación: lo que entró de verdad
/// (<see cref="Amount"/> en <see cref="Currency"/>) y su equivalente en la moneda de la reserva
/// (<see cref="ConvertedAmount"/>), con el <see cref="ExchangeRate"/> congelado al momento.
///
/// <para>
/// El tipo de cambio se congela porque una auditoría tiene que poder reconstruir por qué 380 PEN
/// liquidaron 100 USD, y la tasa de hoy no sirve para explicar un abono de hace seis meses. Sólo
/// <see cref="ConvertedAmount"/> mueve el saldo: sumar montos en monedas distintas daría un número
/// sin sentido.
/// </para>
///
/// <para>
/// <b>Ojo con la dirección de la tasa.</b> Acá se guarda la tasa <i>tal como la dice el voucher</i>
/// —3.80 soles por dólar— y se <b>divide</b>: 380 / 3.80 = 100. Es al revés que
/// <c>CurrencyConversionService</c> y <c>booking_items</c>, que guardan un multiplicador. Se eligió
/// así porque el número de esta fila tiene que poder compararse a simple vista con el comprobante
/// del banco, que es para lo que existe el congelado.
/// </para>
///
/// <para>
/// Una devolución es otra fila de esta misma tabla, apuntando con <see cref="ReversesPaymentId"/>
/// al abono que revierte. No se edita ni se borra el original: el saldo se corrige sumando un
/// movimiento en contra, que es como se corrige una cuenta por cobrar sin perder el rastro.
/// </para>
/// </summary>
public sealed class Payment : AggregateRoot, IFileStorable
{
    public const int CurrencyLength = 3;
    public const int ReferenceMaxLength = 255;
    public const long ReceiptMaxSizeBytes = 5 * 1024 * 1024;

    /// <summary>
    /// El abono es el scope más superficial del comprobante: la ruta queda
    /// <c>payments/{paymentId}/receipt/{archivo}</c>.
    /// </summary>
    public static string StorageBasePath => "payments/{id}";

    public Guid PaymentHolderId { get; private set; }
    public PaymentHolder PaymentHolder { get; private set; } = null!;

    /// <summary>No nulo = esta fila es una devolución del abono al que apunta.</summary>
    public Guid? ReversesPaymentId { get; private set; }
    public Payment? ReversedPayment { get; private set; }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public decimal ExchangeRate { get; private set; }
    public decimal ConvertedAmount { get; private set; }

    public DateTimeOffset PaymentDate { get; private set; }
    public PaymentMethod Method { get; private set; }
    public string? Reference { get; private set; }

    /// <summary>
    /// Voucher del banco o del POS. Se sube después de registrar el movimiento, porque el archivo
    /// se guarda bajo el id del abono y ese id no existe hasta tenerlo creado.
    /// </summary>
    [FileConfig(
        MaxSizeBytes = ReceiptMaxSizeBytes,
        Presets = [ContentTypePreset.Images, ContentTypePreset.Pdf],
        PathSuffix = "receipt"
    )]
    public StoredFile? Receipt { get; private set; }

    public PaymentStatus Status { get; private set; }

    public bool HasReceipt => Receipt is not null;

    public bool IsReversal => ReversesPaymentId is not null;

    /// <summary>Sólo un movimiento aprobado y activo mueve el saldo.</summary>
    public bool CountsTowardsBalance => IsActive && Status == PaymentStatus.Approved;

    /// <summary>
    /// Lo que este movimiento le hace al saldo cobrado: un abono suma, una devolución resta.
    /// Cero si todavía no está aprobado.
    /// </summary>
    public decimal BalanceEffect =>
        !CountsTowardsBalance ? 0
        : IsReversal ? -ConvertedAmount
        : ConvertedAmount;

    /// <summary>Ya resuelto (aprobado o rechazado) no vuelve a verificación.</summary>
    public bool IsPending => Status == PaymentStatus.Verifying;

    /// <summary>
    /// Aprobar una transferencia o un pago con tarjeta sin comprobante es aprobar a ciegas. El
    /// efectivo se exime porque en caja muchas veces no hay papel digitalizable en el momento.
    /// </summary>
    public bool RequiresReceiptToApprove => Method is PaymentMethod.Transfer or PaymentMethod.Card;

    private Payment() { }

    private Payment(
        Guid paymentHolderId,
        Guid? reversesPaymentId,
        decimal amount,
        string currency,
        decimal exchangeRate,
        DateTimeOffset paymentDate,
        PaymentMethod method,
        string? reference
    )
    {
        DomainException.ThrowIf(paymentHolderId == Guid.Empty, "El titular es obligatorio.");
        DomainException.ThrowIf(amount <= 0, "El monto debe ser mayor a cero.");
        ValidateCurrency(currency);
        DomainException.ThrowIf(
            exchangeRate <= 0,
            "El tipo de cambio debe ser mayor a cero. Usa 1 si es en la moneda de la reserva."
        );
        ValidateReference(reference);

        PaymentHolderId = paymentHolderId;
        ReversesPaymentId = reversesPaymentId;
        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
        ExchangeRate = exchangeRate;
        ConvertedAmount = decimal.Round(amount / exchangeRate, 2);
        PaymentDate = paymentDate;
        Method = method;
        Reference = Normalize(reference);
        Status = PaymentStatus.Verifying;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Abono recibido del titular.</summary>
    public static Payment Register(
        Guid paymentHolderId,
        decimal amount,
        string currency,
        decimal exchangeRate,
        DateTimeOffset paymentDate,
        PaymentMethod method,
        string? reference = null
    ) =>
        new(
            paymentHolderId,
            reversesPaymentId: null,
            amount,
            currency,
            exchangeRate,
            paymentDate,
            method,
            reference
        );

    /// <summary>
    /// Devolución total o parcial de un abono ya aprobado. El monto va en positivo igual que un
    /// abono; lo que lo vuelve negativo para el saldo es el vínculo, no el signo.
    /// </summary>
    public static Payment Reverse(
        Payment original,
        decimal amount,
        decimal exchangeRate,
        DateTimeOffset paymentDate,
        PaymentMethod method,
        string? reference = null
    )
    {
        ArgumentNullException.ThrowIfNull(original);
        DomainException.ThrowIf(
            original.IsReversal,
            "No se puede devolver una devolución. Registra un abono nuevo si hace falta."
        );
        DomainException.ThrowIf(
            original.Status != PaymentStatus.Approved || !original.IsActive,
            "Sólo se puede devolver un abono aprobado."
        );

        var reversal = new Payment(
            original.PaymentHolderId,
            reversesPaymentId: original.Id,
            amount,
            original.Currency,
            exchangeRate,
            paymentDate,
            method,
            reference
        );

        // Se compara en la moneda de la reserva: el original pudo entrar a otra tasa.
        DomainException.ThrowIf(
            reversal.ConvertedAmount > original.ConvertedAmount,
            "La devolución no puede superar el monto del abono original."
        );

        return reversal;
    }

    /// <summary>
    /// Editar sólo mientras está en verificación: cambiarle el monto a un movimiento ya aprobado
    /// movería el saldo de una reserva sin dejar rastro de por qué.
    /// </summary>
    public void Update(
        decimal amount,
        string currency,
        decimal exchangeRate,
        DateTimeOffset paymentDate,
        PaymentMethod method,
        string? reference
    )
    {
        DomainException.ThrowIf(
            !IsPending,
            "Sólo se puede editar un movimiento que siga en verificación."
        );
        DomainException.ThrowIf(amount <= 0, "El monto debe ser mayor a cero.");
        ValidateCurrency(currency);
        DomainException.ThrowIf(exchangeRate <= 0, "El tipo de cambio debe ser mayor a cero.");
        ValidateReference(reference);

        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
        ExchangeRate = exchangeRate;
        ConvertedAmount = decimal.Round(amount / exchangeRate, 2);
        PaymentDate = paymentDate;
        Method = method;
        Reference = Normalize(reference);
        TouchUpdatedAt();
    }

    public void Approve()
    {
        DomainException.ThrowIf(
            !IsPending,
            "Sólo se puede aprobar un movimiento que siga en verificación."
        );
        DomainException.ThrowIf(
            RequiresReceiptToApprove && !HasReceipt,
            "Un pago con tarjeta o transferencia necesita comprobante para aprobarse."
        );
        Status = PaymentStatus.Approved;
        TouchUpdatedAt();
    }

    public void Reject()
    {
        DomainException.ThrowIf(
            !IsPending,
            "Sólo se puede rechazar un movimiento que siga en verificación."
        );
        Status = PaymentStatus.Rejected;
        TouchUpdatedAt();
    }

    /// <summary>
    /// Adjunta o reemplaza el comprobante. Se permite también sobre un movimiento ya aprobado:
    /// sumar el respaldo de algo que ya se cobró mejora el expediente, no altera el saldo.
    /// </summary>
    public void AttachReceipt(StoredFile receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        Receipt = receipt;
        TouchUpdatedAt();
    }

    /// <summary>
    /// Quita el comprobante. No se puede si el movimiento ya está aprobado y su forma de pago lo
    /// exigía: dejaría aprobado algo que hoy no se podría aprobar.
    /// </summary>
    public void RemoveReceipt()
    {
        DomainException.ThrowIf(
            RequiresReceiptToApprove && Status == PaymentStatus.Approved,
            "No se puede quitar el comprobante de un pago con tarjeta o transferencia ya aprobado."
        );
        Receipt = null;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    private static void ValidateCurrency(string currency)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(currency), "La moneda es obligatoria.");
        DomainException.ThrowIf(
            currency.Trim().Length != CurrencyLength,
            "La moneda debe ser un código ISO de 3 letras."
        );
    }

    private static void ValidateReference(string? reference) =>
        DomainException.ThrowIf(
            reference is not null && reference.Trim().Length > ReferenceMaxLength,
            $"La referencia no puede superar {ReferenceMaxLength} caracteres."
        );

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
