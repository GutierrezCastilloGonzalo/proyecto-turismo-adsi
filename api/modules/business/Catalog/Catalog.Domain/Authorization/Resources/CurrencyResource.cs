using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Monedas", "Catálogo ISO 4217 de monedas oficiales")]
public sealed class CurrencyResource : IResourceDefinition, IModuleScopedResource
{
    private CurrencyResource() { }

    public static string ResourceName => "Currency";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver monedas")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear moneda")]
        public const string Create = "Create";

        [PermissionDisplay("Editar moneda")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar moneda")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar moneda")]
        public const string Delete = "Delete";

        [PermissionDisplay("Sincronizar catálogo ISO 4217")]
        public const string Sync = "Sync";
    }
}
