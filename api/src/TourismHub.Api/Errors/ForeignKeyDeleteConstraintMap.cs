using Setup.Domain.Exceptions;

namespace TourismHub.Api.Errors;

/// <summary>
/// Mapea nombres de foreign keys de PostgreSQL (código 23503) a mensajes amigables para el usuario.
/// </summary>
public static class ForeignKeyDeleteConstraintMap
{
    private static readonly Dictionary<string, string> ByConstraintName = new(
        StringComparer.Ordinal
    )
    {
        ["FK_account_roles_roles_RoleId"] = DeleteConflictMessages.RoleInUseByAccounts,
        ["FK_account_roles_accounts_AccountId"] = DeleteConflictMessages.AccountInUse,
        ["suppliers_category_fkey"] = DeleteConflictMessages.SupplierCategoryInUse,
        ["suppliers_person_fkey"] = DeleteConflictMessages.PersonInUseBySuppliers,
        ["tour_services_service_fkey"] = DeleteConflictMessages.ServiceInUseByTours,
        ["tour_recommendations_recommendation_fkey"] =
            DeleteConflictMessages.RecommendationInUseByTours,

        ["supplier_services_service_fkey"] = DeleteConflictMessages.ServiceInUseBySupplierServices,
        ["supplier_services_currency_fkey"] = DeleteConflictMessages.CurrencyInUse,
        ["rates_currency_fkey"] = DeleteConflictMessages.CurrencyInUse,

        ["customers_person_fkey"] = DeleteConflictMessages.PersonInUseByCustomers,
        ["customers_language_fkey"] = DeleteConflictMessages.LanguageInUseByCustomers,
        ["sellers_person_fkey"] = DeleteConflictMessages.PersonInUseBySellers,

        ["itinerary_costs_currency_fkey"] = DeleteConflictMessages.CurrencyInUseByItineraryCosts,

        ["booking_items_tour_fkey"] = DeleteConflictMessages.TourInUseByBookings,
        ["booking_itinerary_costs_service_fkey"] =
            DeleteConflictMessages.ServiceInUseByBookingItineraries,
        ["booking_itinerary_costs_supplier_fkey"] =
            DeleteConflictMessages.SupplierInUseByBookingItineraries,
        ["booking_itinerary_costs_currency_fkey"] =
            DeleteConflictMessages.CurrencyInUseByBookingItineraries,
        ["bookings_customer_fkey"] = DeleteConflictMessages.CustomerInUseByBookings,
        ["bookings_seller_fkey"] = DeleteConflictMessages.SellerInUseByBookings,
        ["bookings_language_fkey"] = DeleteConflictMessages.LanguageInUseByBookings,
        ["booking_status_transitions_booking_fkey"] =
            DeleteConflictMessages.BookingInUseByTransitions,
        ["booking_status_transitions_reason_fkey"] =
            DeleteConflictMessages.ReversalReasonInUseByTransitions,

        ["purchase_order_lines_cost_fkey"] =
            DeleteConflictMessages.BookingCostInUseByPurchaseOrders,
        ["purchase_order_lines_service_fkey"] = DeleteConflictMessages.ServiceInUseByPurchaseOrders,
        ["purchase_orders_supplier_fkey"] = DeleteConflictMessages.SupplierInUseByPurchaseOrders,
        ["purchase_orders_currency_fkey"] = DeleteConflictMessages.CurrencyInUseByPurchaseOrders,
    };

    public static bool TryGetMessage(string? constraintName, out string message)
    {
        if (
            !string.IsNullOrEmpty(constraintName)
            && ByConstraintName.TryGetValue(constraintName, out message!)
        )
            return true;

        message = string.Empty;
        return false;
    }

    public static string FallbackDetail(string? tableName) =>
        string.IsNullOrWhiteSpace(tableName)
            ? "No se puede eliminar: el registro sigue referenciado por otros elementos del sistema."
            : $"No se puede eliminar: sigue referenciado desde «{tableName}».";
}
