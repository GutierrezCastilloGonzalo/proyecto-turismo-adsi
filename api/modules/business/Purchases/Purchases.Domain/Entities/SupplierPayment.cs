using Purchases.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Storage.Domain.ValueObjects;

namespace Purchases.Domain.Entities;

/// <summary>
/// Pago hecho a un proveedor contra una orden de compra, siempre en la moneda de la orden (sin
/// tipo de cambio en el MVP).
///
/// <para>
/// A diferencia de los abonos de cobranzas no pasa por verificación: allá registra el asesor y
/// aprueba otra persona; acá registra quien paga. Tampoco se edita: un pago mal cargado se anula
/// con motivo (soft delete) y se registra de nuevo, para que el saldo nunca cambie sin rastro.
/// </para>
///
/// <para>
/// El tope (no pagar más que el total) lo valida <see cref="PurchaseOrder.EnsureCanReceivePayment"/>
/// en el caso de uso, porque necesita la suma de los otros pagos.
/// </para>
/// </summary>
public sealed class SupplierPayment : AggregateRoot, IFileStorable
{
    public const int ReferenceMaxLength = 255;
    public const int VoidReasonMaxLength = 500;
    public const long ReceiptMaxSizeBytes = 5 * 1024 * 1024;

    /// <summary>Ruta del voucher: <c>supplier-payments/{paymentId}/receipt/{archivo}</c>.</summary>
    public static string StorageBasePath => "supplier-payments/{id}";

    public Guid PurchaseOrderId { get; private set; }
    public PurchaseOrder PurchaseOrder { get; private set; } = null!;
    public decimal Amount { get; private set; }
    public DateTimeOffset PaymentDate { get; private set; }
    public SupplierPaymentMethod Method { get; private set; }

    /// <summary>Número de operación del banco o del POS.</summary>
    public string? Reference { get; private set; }

    /// <summary>
    /// Voucher. Se sube después de registrar el pago: el archivo se guarda bajo el id del pago.
    /// </summary>
    [FileConfig(
        MaxSizeBytes = ReceiptMaxSizeBytes,
        Presets = [ContentTypePreset.Images, ContentTypePreset.Pdf],
        PathSuffix = "receipt"
    )]
    public StoredFile? Receipt { get; private set; }

    /// <summary>Por qué se anuló; null mientras el pago está vigente.</summary>
    public string? VoidReason { get; private set; }

    public bool HasReceipt => Receipt is not null;

    /// <summary>Sólo un pago vigente descuenta deuda.</summary>
    public bool CountsTowardsBalance => IsActive;

    private SupplierPayment() { }

    private SupplierPayment(
        Guid purchaseOrderId,
        decimal amount,
        DateTimeOffset paymentDate,
        SupplierPaymentMethod method,
        string? reference
    )
    {
        DomainException.ThrowIf(
            purchaseOrderId == Guid.Empty,
            "La orden de compra es obligatoria."
        );
        DomainException.ThrowIf(amount <= 0, "El monto debe ser mayor a cero.");
        // La columna es numeric(12,2): con más decimales Postgres redondea y lo guardado deja de
        // ser lo validado (0.004 se volvería 0.00 y violaría el CHECK de monto positivo).
        DomainException.ThrowIf(
            decimal.Round(amount, 2) != amount,
            "El monto admite como máximo 2 decimales."
        );
        DomainException.ThrowIf(
            reference is not null && reference.Trim().Length > ReferenceMaxLength,
            $"La referencia no puede superar {ReferenceMaxLength} caracteres."
        );

        PurchaseOrderId = purchaseOrderId;
        Amount = amount;
        PaymentDate = paymentDate;
        Method = method;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static SupplierPayment Register(
        Guid purchaseOrderId,
        decimal amount,
        DateTimeOffset paymentDate,
        SupplierPaymentMethod method,
        string? reference = null
    ) => new(purchaseOrderId, amount, paymentDate, method, reference);

    public void Void(string reason)
    {
        DomainException.ThrowIf(!IsActive, "Este pago ya está anulado.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(reason),
            "El motivo de anulación es obligatorio."
        );
        DomainException.ThrowIf(
            reason.Trim().Length > VoidReasonMaxLength,
            $"El motivo no puede superar {VoidReasonMaxLength} caracteres."
        );

        VoidReason = reason.Trim();
        SoftDelete();
        TouchUpdatedAt();
    }

    /// <summary>
    /// Un pago anulado ya no se documenta: el voucher va con el pago que lo reemplace. El caso de
    /// uso lo pregunta ANTES de subir el archivo, para no dejar huérfanos en el bucket.
    /// </summary>
    public void EnsureCanAttachReceipt() =>
        DomainException.ThrowIf(!IsActive, "Un pago anulado no admite voucher.");

    public void AttachReceipt(StoredFile receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        EnsureCanAttachReceipt();
        Receipt = receipt;
        TouchUpdatedAt();
    }
}
