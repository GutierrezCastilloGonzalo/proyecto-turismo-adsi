namespace Billing.Application.Dtos;

// ── Titulares ────────────────────────────────────────────────────────────────

public sealed record CreatePaymentHolderRequest(string FullName, decimal AssignedAmount);

public sealed record UpdatePaymentHolderRequest(string FullName, decimal AssignedAmount);

public sealed record PaymentHolderResponse(
    Guid Id,
    Guid BookingId,
    string FullName,
    decimal AssignedAmount,
    /// <summary>Neto cobrado: abonos aprobados menos devoluciones aprobadas.</summary>
    decimal PaidAmount,
    /// <summary>Lo que falta cobrarle. Negativo = pagó de más.</summary>
    decimal Balance,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

// ── Abonos ───────────────────────────────────────────────────────────────────

public sealed record RegisterPaymentRequest(
    decimal Amount,
    string Currency,
    /// <summary>1 cuando el abono es en la moneda de la reserva.</summary>
    decimal ExchangeRate,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference = null
);

public sealed record UpdatePaymentRequest(
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference = null
);

/// <summary>
/// La devolución hereda la moneda del abono original —no se devuelve en otra divisa— así que sólo
/// se piden monto, tasa del día y cómo se entregó la plata.
/// </summary>
public sealed record RefundPaymentRequest(
    decimal Amount,
    decimal ExchangeRate,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference = null
);

public sealed record PaymentResponse(
    Guid Id,
    Guid PaymentHolderId,
    /// <summary>No nulo = es una devolución del abono al que apunta.</summary>
    Guid? ReversesPaymentId,
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    /// <summary>Equivalente en la moneda de la reserva; es lo que mueve el saldo.</summary>
    decimal ConvertedAmount,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference,
    string? ReceiptUrl,
    string Status,
    bool IsActive,
    DateTimeOffset CreatedAt
);

// ── Vistas transversales (no cuelgan de una reserva) ─────────────────────────

/// <summary>
/// Un movimiento visto desde fuera de su reserva. Lleva el contexto que un revisor necesita para
/// decidir sin abrir la ficha: de qué reserva es, de quién, y en qué moneda está la deuda.
/// </summary>
public sealed record PaymentInboxItemResponse(
    Guid Id,
    Guid PaymentHolderId,
    Guid BookingId,
    string BookingCode,
    string HolderName,
    string BookingCurrency,
    Guid? ReversesPaymentId,
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    decimal ConvertedAmount,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference,
    string? ReceiptUrl,
    string Status,
    DateTimeOffset CreatedAt
);

/// <summary>Una reserva con saldo pendiente, para la vista de cuentas por cobrar.</summary>
public sealed record ReceivableResponse(
    Guid BookingId,
    string BookingCode,
    string BookingName,
    string CustomerName,
    string Currency,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Balance,
    /// <summary>Null mientras la reserva es cotización sin fecha; esas van al final del orden.</summary>
    DateOnly? TravelDate,
    string BookingStatus
);

// ── Estado de cuenta ─────────────────────────────────────────────────────────

/// <summary>
/// Lo que un asesor necesita ver de un vistazo. <paramref name="AssignedAmount"/> y
/// <paramref name="TotalAmount"/> se muestran juntos a propósito: si no coinciden, hay deuda sin
/// titular asignado y eso se avisa en vez de corregirse solo.
/// </summary>
public sealed record BookingAccountResponse(
    Guid BookingId,
    string Currency,
    decimal TotalAmount,
    decimal AssignedAmount,
    decimal PaidAmount,
    decimal Balance,
    bool IsFullyAssigned,
    IReadOnlyList<PaymentHolderResponse> Holders,
    IReadOnlyList<PaymentResponse> Payments
);
