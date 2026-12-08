namespace Setup.Domain.Exceptions;

/// <summary>
/// Mensajes estándar de dominio cuando una operación viola una restricción de unicidad (Postgres 23505).
/// </summary>
public static class UniqueConstraintMessages
{
    public const string Title = "Registro duplicado";

    public const string Generic = "Ya existe un registro con estos datos.";

    public const string PersonAlreadySupplier =
        "Ya existe un proveedor registrado para esta persona.";

    public const string PersonAlreadyCustomer =
        "Ya existe un cliente registrado para esta persona.";

    public const string PersonAlreadySeller = "Ya existe un asesor registrado para esta persona.";

    public const string AccountAlreadyLinkedToSeller =
        "Esa cuenta ya está vinculada a otro asesor.";

    public const string BookingCostAlreadyOrdered =
        "Ese costo ya está en otra orden de compra viva. Actualiza la vista y vuelve a intentarlo.";

    public const string PurchaseOrderCodeTaken =
        "Otra orden de compra tomó el mismo código al mismo tiempo. Vuelve a intentarlo.";
}
