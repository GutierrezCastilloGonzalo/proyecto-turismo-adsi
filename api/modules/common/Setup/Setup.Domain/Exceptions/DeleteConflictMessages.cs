namespace Setup.Domain.Exceptions;

/// <summary>
/// Mensajes estándar de dominio cuando un borrado entra en conflicto con una clave foránea (FK Restrict).
/// </summary>
public static class DeleteConflictMessages
{
    public const string Title = "No se puede eliminar";

    public const string RoleInUseByAccounts =
        "No se puede eliminar el rol: tiene una o más cuentas de usuario asociadas.";

    public const string AccountInUse =
        "No se puede eliminar la cuenta: tiene registros o sesiones asociadas activas.";

    public const string SupplierCategoryInUse =
        "No se puede eliminar la categoría: hay proveedores asociados.";

    public const string PersonInUseBySuppliers =
        "No se puede eliminar la persona: está registrada como proveedor.";

    public const string ServiceInUseByTours =
        "No se puede eliminar el servicio: está declarado en uno o más tours.";

    public const string RecommendationInUseByTours =
        "No se puede eliminar la recomendación: está asociada a uno o más tours.";

    public const string ServiceInUseBySupplierServices =
        "No se puede eliminar el servicio: hay tarifas de compra asociadas.";

    public const string CurrencyInUse = "No se puede eliminar la moneda: hay tarifarios asociados.";

    public const string PersonInUseByCustomers =
        "No se puede eliminar la persona: está registrada como cliente.";

    public const string LanguageInUseByCustomers =
        "No se puede eliminar el idioma: hay clientes asociados.";

    public const string PersonInUseBySellers =
        "No se puede eliminar la persona: está registrada como asesor.";

    public const string CurrencyInUseByItineraryCosts =
        "No se puede eliminar esta moneda porque tiene costos de itinerario asociados.";

    public const string ServiceInUseByBookingItineraries =
        "No se puede eliminar este servicio porque está en el itinerario de una reserva.";

    public const string SupplierInUseByBookingItineraries =
        "No se puede eliminar este proveedor porque está en el itinerario de una reserva.";

    public const string CurrencyInUseByBookingItineraries =
        "No se puede eliminar esta moneda porque está en el itinerario de una reserva.";

    public const string TourInUseByBookings =
        "No se puede eliminar este tour porque tiene reservas asociadas.";

    public const string CustomerInUseByBookings =
        "No se puede eliminar el cliente: tiene reservas asociadas.";

    public const string SellerInUseByBookings =
        "No se puede eliminar el asesor: tiene reservas asociadas.";

    public const string LanguageInUseByBookings =
        "No se puede eliminar el idioma: tiene reservas asociadas.";

    public const string BookingInUseByTransitions =
        "No se puede eliminar la reserva: tiene historial de estados asociado.";

    public const string ReversalReasonInUseByTransitions =
        "No se puede eliminar el motivo: está usado en el historial de reservas.";

    public const string BookingCostInUseByPurchaseOrders =
        "No se puede quitar este costo: ya tiene una orden de compra. Anula la orden o quita la línea primero.";

    public const string SupplierInUseByPurchaseOrders =
        "No se puede eliminar este proveedor porque tiene órdenes de compra.";

    public const string ServiceInUseByPurchaseOrders =
        "No se puede eliminar este servicio porque está en una orden de compra.";

    public const string CurrencyInUseByPurchaseOrders =
        "No se puede eliminar esta moneda porque está en una orden de compra.";
}
