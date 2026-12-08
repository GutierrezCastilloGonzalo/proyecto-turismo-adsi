using Setup.Domain.Exceptions;

namespace TourismHub.Api.Errors;

/// <summary>
/// Mapea nombres de índices/constraints únicos de PostgreSQL (código 23505) a mensajes amigables para el usuario.
/// </summary>
public static class UniqueConstraintMap
{
    private static readonly Dictionary<string, string> ByConstraintName = new(
        StringComparer.Ordinal
    )
    {
        ["IX_suppliers_PersonId"] = UniqueConstraintMessages.PersonAlreadySupplier,
        ["IX_customers_PersonId"] = UniqueConstraintMessages.PersonAlreadyCustomer,
        ["IX_sellers_PersonId"] = UniqueConstraintMessages.PersonAlreadySeller,
        ["IX_sellers_AccountId"] = UniqueConstraintMessages.AccountAlreadyLinkedToSeller,
        ["purchase_order_lines_cost_live_uidx"] =
            UniqueConstraintMessages.BookingCostAlreadyOrdered,
        ["IX_purchase_orders_Code"] = UniqueConstraintMessages.PurchaseOrderCodeTaken,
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

    public static string FallbackDetail() => UniqueConstraintMessages.Generic;
}
