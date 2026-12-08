using Auth.Domain.Authorization;

namespace Pricing.Domain.Authorization;

public sealed class PricingPermissionModule : IPermissionModule
{
    private PricingPermissionModule() { }

    public static string Id => "Pricing";
    public static string Label => "Tarifas y Precios";
    public static string? Description =>
        "Gestión de tipos de cambio diarios, tarifas de tours y extras.";
    public static int Order => 40;
    public static string? IconKey => "calculator";
    public static string? RouteKey => "pricing";
}
