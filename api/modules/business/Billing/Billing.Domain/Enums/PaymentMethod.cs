namespace Billing.Domain.Enums;

/// <summary>
/// Cómo entró la plata. Se guarda como string (ver la configuración EF), no como int: el valor
/// aparece en reportes contables y un número suelto ahí no dice nada.
/// </summary>
public enum PaymentMethod
{
    Card,
    Transfer,
    Cash,
}
