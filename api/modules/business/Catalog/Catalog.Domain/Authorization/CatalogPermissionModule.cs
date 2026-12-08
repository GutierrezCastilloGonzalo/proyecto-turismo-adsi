using Auth.Domain.Authorization;

namespace Catalog.Domain.Authorization;

public sealed class CatalogPermissionModule : IPermissionModule
{
    private CatalogPermissionModule() { }

    public static string Id => "Catalog";
    public static string Label => "Catálogo";
    public static string? Description => "Catálogos maestros de la oferta turística.";
    public static int Order => 20;
    public static string? IconKey => "book-open";
    public static string? RouteKey => "catalog";
}
