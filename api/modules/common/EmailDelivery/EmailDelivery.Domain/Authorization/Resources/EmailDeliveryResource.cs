using Auth.Domain.Authorization;

namespace EmailDelivery.Domain.Authorization.Resources;

[PermissionDisplay("Entrega de correos", "Consultar y recuperar entregas de correo del sistema")]
public sealed class EmailDeliveryResource : IResourceDefinition, IModuleScopedResource
{
    private EmailDeliveryResource() { }

    public static string ResourceName => "EmailDelivery";
    public static string Module => EmailDeliveryPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver entrega de correos")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Reintentar correos fallidos")]
        public const string Retry = "Retry";
    }
}
