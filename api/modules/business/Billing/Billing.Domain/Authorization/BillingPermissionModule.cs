using Auth.Domain.Authorization;

namespace Billing.Domain.Authorization;

public sealed class BillingPermissionModule : IPermissionModule
{
    private BillingPermissionModule() { }

    public static string Id => "Billing";
    public static string Label => "Cobranzas";
    public static string? Description =>
        "Titulares de pago de una reserva y los abonos recibidos de cada uno.";
    public static int Order => 50;
    public static string? IconKey => "wallet";
    public static string? RouteKey => "billing";
}
