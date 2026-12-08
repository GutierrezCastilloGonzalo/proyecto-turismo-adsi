using Auth.Domain.Authorization;
using Operations.Domain.Authorization;

namespace Operations.Domain.Authorization.Resources;

[PermissionDisplay(
    "Incidencias",
    "Imprevistos, quejas o problemas logísticos durante la operación y su sobrecosto"
)]
public sealed class IncidentResource : IResourceDefinition, IModuleScopedResource
{
    private IncidentResource() { }

    public static string ResourceName => "Incident";
    public static string Module => OperationsPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver incidencias")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Reportar incidencia")]
        public const string Create = "Create";

        [PermissionDisplay("Cambiar estado")]
        public const string ChangeStatus = "ChangeStatus";
    }
}
