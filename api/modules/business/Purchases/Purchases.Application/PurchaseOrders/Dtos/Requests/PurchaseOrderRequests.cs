namespace Purchases.Application.PurchaseOrders.Dtos;

/// <summary>
/// <c>CostIds</c> null = todos los costos elegibles de la reserva. Con lista, sólo esos (el botón
/// "Generar compra" de un costo manda uno).
/// </summary>
public sealed record GeneratePurchaseOrdersRequest(IReadOnlyList<Guid>? CostIds = null);

/// <summary>Reemplaza ambos campos: null borra la nota o el vencimiento.</summary>
public sealed record UpdatePurchaseOrderRequest(string? Notes, DateOnly? PaymentDueDate);

/// <summary>Lo pactado con el proveedor; puede diferir del estimado de la venta.</summary>
public sealed record UpdatePurchaseOrderLineRequest(decimal Quantity, decimal UnitPrice);

/// <summary>Código que devolvió el proveedor al aceptar (localizador, número de reserva).</summary>
public sealed record ConfirmPurchaseOrderRequest(string ConfirmationCode);

/// <summary>Por qué se anula; queda en la orden y en el PDF.</summary>
public sealed record CancelPurchaseOrderRequest(string Reason);
