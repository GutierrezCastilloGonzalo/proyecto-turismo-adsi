using System.Globalization;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Purchases.Domain.Entities;

/// <summary>
/// Orden de compra: lo que se le pide a UN proveedor para UNA reserva, en UNA moneda. Agrupa
/// los costos del itinerario de la venta que ese proveedor cubre.
///
/// <para>
/// Es también la cuenta por pagar: por ser de un solo proveedor y una sola moneda, el saldo es
/// <see cref="TotalAmount"/> menos los pagos activos, sin entidad intermedia como el titular de
/// cobranzas. Los pagos son otro agregado (<see cref="SupplierPayment"/>); las reglas que los
/// cruzan con la orden reciben lo ya pagado como argumento.
/// </para>
///
/// <para>
/// Ciclo: DRAFT → SENT → CONFIRMED, y CANCELLED desde cualquiera (final). Las líneas sólo se
/// tocan en DRAFT, así que el total queda fijo antes del primer pago.
/// </para>
/// </summary>
public sealed class PurchaseOrder : AggregateRoot
{
    public const string StatusDraft = "DRAFT";
    public const string StatusSent = "SENT";
    public const string StatusConfirmed = "CONFIRMED";
    public const string StatusCancelled = "CANCELLED";

    /// <summary>Los cuatro estados, para validar filtros de listados.</summary>
    public static readonly string[] AllowedStatuses =
    [
        StatusDraft,
        StatusSent,
        StatusConfirmed,
        StatusCancelled,
    ];

    public const string PaymentUnpaid = "UNPAID";
    public const string PaymentPartial = "PARTIAL";
    public const string PaymentPaid = "PAID";

    public const int CodeMaxLength = 20;
    public const int ConfirmationCodeMaxLength = 100;
    public const int NotesMaxLength = 2000;
    public const int CancellationReasonMaxLength = 500;

    private readonly List<PurchaseOrderLine> _lines = [];

    /// <summary>Código legible <c>OC-2026-0001</c>, generado por el caso de uso.</summary>
    public string Code { get; private set; } = null!;

    public Guid BookingId { get; private set; }
    public Sales.Domain.Entities.Booking Booking { get; private set; } = null!;
    public Guid SupplierId { get; private set; }
    public Suppliers.Domain.Entities.Supplier Supplier { get; private set; } = null!;
    public Guid CurrencyId { get; private set; }
    public Catalog.Domain.Entities.Currency Currency { get; private set; } = null!;

    public string Status { get; private set; } = null!;

    /// <summary>Lo devuelve el proveedor al aceptar; obligatorio para confirmar.</summary>
    public string? ConfirmationCode { get; private set; }

    /// <summary>Indicaciones para el proveedor; salen en el PDF.</summary>
    public string? Notes { get; private set; }

    public DateOnly? PaymentDueDate { get; private set; }

    /// <summary>Suma de las líneas. Lo recalcula la propia orden, nunca el cliente.</summary>
    public decimal TotalAmount { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<PurchaseOrderLine> Lines => _lines.AsReadOnly();

    public bool CanEditLines => Status == StatusDraft;
    public bool IsLive => Status != StatusCancelled;

    /// <summary>Desde SENT: los proveedores suelen pedir adelanto antes de confirmar.</summary>
    public bool CanReceivePayments => Status is StatusSent or StatusConfirmed;

    private PurchaseOrder() { }

    public PurchaseOrder(string code, Guid bookingId, Guid supplierId, Guid currencyId)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(code), "El código es obligatorio.");
        DomainException.ThrowIf(
            code.Trim().Length > CodeMaxLength,
            $"El código no puede superar {CodeMaxLength} caracteres."
        );
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(supplierId == Guid.Empty, "El proveedor es obligatorio.");
        DomainException.ThrowIf(currencyId == Guid.Empty, "La moneda es obligatoria.");

        Code = code.Trim();
        BookingId = bookingId;
        SupplierId = supplierId;
        CurrencyId = currencyId;
        Status = StatusDraft;
        TotalAmount = 0m;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public PurchaseOrderLine AddLine(
        Guid? bookingItineraryCostId,
        Guid serviceId,
        string serviceName,
        int dayNumber,
        DateOnly? serviceDate,
        string billingUnit,
        decimal quantity,
        decimal unitPrice
    )
    {
        EnsureDraft();
        DomainException.ThrowIf(
            bookingItineraryCostId is not null
                && _lines.Any(l => l.BookingItineraryCostId == bookingItineraryCostId),
            "Ese costo ya está en esta orden."
        );

        var line = new PurchaseOrderLine(
            Id,
            bookingItineraryCostId,
            serviceId,
            serviceName,
            dayNumber,
            serviceDate,
            billingUnit,
            quantity,
            unitPrice
        );
        _lines.Add(line);
        RecalculateTotal();
        return line;
    }

    public void UpdateLine(Guid lineId, decimal quantity, decimal unitPrice)
    {
        EnsureDraft();
        FindLine(lineId).Update(quantity, unitPrice);
        RecalculateTotal();
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureDraft();
        _lines.Remove(FindLine(lineId));
        RecalculateTotal();
    }

    /// <summary>Notas y vencimiento se ajustan mientras la orden siga viva, incluso confirmada.</summary>
    public void UpdateDetails(string? notes, DateOnly? paymentDueDate)
    {
        DomainException.ThrowIf(!IsLive, "Una orden anulada no se edita.");
        DomainException.ThrowIf(
            (notes?.Trim().Length ?? 0) > NotesMaxLength,
            $"Las notas no pueden superar {NotesMaxLength} caracteres."
        );

        Notes = Normalize(notes);
        PaymentDueDate = paymentDueDate;
        TouchUpdatedAt();
    }

    public void Send()
    {
        DomainException.ThrowIf(Status != StatusDraft, "Sólo se envía una orden en borrador.");
        DomainException.ThrowIf(_lines.Count == 0, "La orden no tiene líneas.");

        Status = StatusSent;
        SentAt = DateTimeOffset.UtcNow;
        TouchUpdatedAt();
    }

    public void Confirm(string confirmationCode)
    {
        DomainException.ThrowIf(
            Status != StatusSent,
            "Sólo se confirma una orden enviada al proveedor."
        );
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(confirmationCode),
            "El código de confirmación del proveedor es obligatorio."
        );
        DomainException.ThrowIf(
            confirmationCode.Trim().Length > ConfirmationCodeMaxLength,
            $"El código de confirmación no puede superar {ConfirmationCodeMaxLength} caracteres."
        );

        Status = StatusConfirmed;
        ConfirmationCode = confirmationCode.Trim();
        ConfirmedAt = DateTimeOffset.UtcNow;
        TouchUpdatedAt();
    }

    /// <summary>
    /// Final. Suelta los costos de la venta para que se puedan volver a comprar; lo ya pagado no
    /// se toca y queda como devolución pendiente (<see cref="RequiresSupplierRefund"/>).
    /// </summary>
    public void Cancel(string reason)
    {
        DomainException.ThrowIf(!IsLive, "La orden ya está anulada.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(reason),
            "El motivo de anulación es obligatorio."
        );
        DomainException.ThrowIf(
            reason.Trim().Length > CancellationReasonMaxLength,
            $"El motivo no puede superar {CancellationReasonMaxLength} caracteres."
        );

        Status = StatusCancelled;
        CancellationReason = reason.Trim();
        CancelledAt = DateTimeOffset.UtcNow;
        foreach (var line in _lines)
            line.DetachCost();
        TouchUpdatedAt();
    }

    /// <summary>
    /// Lo que todavía se le debe al proveedor. Una orden anulada no debe nada (0): lo que se le
    /// haya pagado no se resta acá, se ve en lo pagado y en <see cref="RequiresSupplierRefund"/>.
    /// </summary>
    public decimal BalanceFor(decimal paidAmount) => BalanceOf(Status, TotalAmount, paidAmount);

    /// <summary>
    /// Cuánto del total se le entregó al proveedor (UNPAID / PARTIAL / PAID). Se calcula igual en
    /// una orden anulada: es el dato que hace falta para pedir la devolución.
    /// </summary>
    public string PaymentStatusFor(decimal paidAmount) => PaymentStatusOf(TotalAmount, paidAmount);

    public bool RequiresSupplierRefund(decimal paidAmount) =>
        RequiresSupplierRefundOf(Status, paidAmount);

    /// <summary>
    /// <see cref="BalanceFor"/> sin la entidad, para listados que leen estado, total y lo pagado
    /// en una proyección SQL. Una sola regla para los dos caminos.
    /// </summary>
    public static decimal BalanceOf(string status, decimal totalAmount, decimal paidAmount) =>
        status != StatusCancelled ? totalAmount - paidAmount : 0m;

    /// <summary><see cref="PaymentStatusFor"/> sin la entidad (ver <see cref="BalanceOf"/>).</summary>
    public static string PaymentStatusOf(decimal totalAmount, decimal paidAmount)
    {
        if (paidAmount <= 0)
            return PaymentUnpaid;
        return paidAmount >= totalAmount ? PaymentPaid : PaymentPartial;
    }

    /// <summary><see cref="RequiresSupplierRefund"/> sin la entidad (ver <see cref="BalanceOf"/>).</summary>
    public static bool RequiresSupplierRefundOf(string status, decimal paidAmount) =>
        status == StatusCancelled && paidAmount > 0;

    /// <summary>
    /// Regla del pago al proveedor. La orden no conoce sus pagos (otro agregado), así que el caso
    /// de uso le pasa lo ya pagado, sumado DESPUÉS de bloquear la orden (contrato de locks en
    /// <c>IPurchaseOrderRepository</c>): sumado antes, dos pagos simultáneos sobrepagarían.
    /// </summary>
    public void EnsureCanReceivePayment(decimal alreadyPaid, decimal amount)
    {
        // Lo pagado es una suma de montos positivos: negativo es un error del llamador, no del
        // usuario, y dejaría pasar un pago mayor que el total.
        ArgumentOutOfRangeException.ThrowIfNegative(alreadyPaid);
        DomainException.ThrowIf(
            !CanReceivePayments,
            "Sólo se registran pagos de una orden enviada o confirmada."
        );
        DomainException.ThrowIf(amount <= 0, "El monto debe ser mayor a cero.");
        DomainException.ThrowIf(
            decimal.Round(amount, 2) != amount,
            "El monto admite como máximo 2 decimales."
        );
        // Cultura invariante: el saldo sale con punto decimal en cualquier servidor.
        DomainException.ThrowIf(
            alreadyPaid + amount > TotalAmount,
            string.Create(
                CultureInfo.InvariantCulture,
                $"El pago supera el saldo de la orden ({BalanceFor(alreadyPaid):0.00})."
            )
        );
    }

    private void EnsureDraft() =>
        DomainException.ThrowIf(
            Status != StatusDraft,
            "Las líneas sólo se modifican con la orden en borrador."
        );

    private PurchaseOrderLine FindLine(Guid lineId) =>
        _lines.FirstOrDefault(l => l.Id == lineId)
        ?? throw new DomainException("La línea no pertenece a esta orden.");

    private void RecalculateTotal()
    {
        TotalAmount = _lines.Sum(l => l.LineTotal);
        TouchUpdatedAt();
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
