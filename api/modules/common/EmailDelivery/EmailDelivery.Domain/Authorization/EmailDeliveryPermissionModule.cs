using Auth.Domain.Authorization;

namespace EmailDelivery.Domain.Authorization;

public sealed class EmailDeliveryPermissionModule : IPermissionModule
{
    private EmailDeliveryPermissionModule() { }

    public static string Id => "EmailDelivery";
    public static string Label => "Entrega de correos";
    public static string? Description => "Supervisión y recuperación de correos transaccionales.";
    public static int Order => 90;
    public static string? IconKey => "mail";
    public static string? RouteKey => "email-deliveries";
}
