namespace Correspondence.Domain.Enums;

/// <summary>
/// Categoría de Gmail (label <c>X-GM-LABELS CATEGORY_*</c>) con la que llegó el primer mensaje
/// de un hilo. Solo Gmail las usa hoy; un proveedor futuro sin este concepto (ver roadmap de
/// Outlook en docs/correspondence.md) simplemente siempre produce Primary.
/// </summary>
public enum EmailCategory
{
    Primary = 0,
    Social = 1,
    Promotions = 2,
    Updates = 3,
    Forums = 4,
}
