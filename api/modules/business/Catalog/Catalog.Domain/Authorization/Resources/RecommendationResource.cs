using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Recomendaciones", "Recomendaciones maestras para los tours")]
public sealed class RecommendationResource : IResourceDefinition, IModuleScopedResource
{
    private RecommendationResource() { }

    public static string ResourceName => "Recommendation";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver recomendaciones")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear recomendación")]
        public const string Create = "Create";

        [PermissionDisplay("Editar recomendación")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar recomendación")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar recomendación")]
        public const string Delete = "Delete";
    }
}
