using Auth.Domain.Authorization;

namespace I18n.Domain.Authorization;

public sealed class I18nPermissionModule : IPermissionModule
{
    private I18nPermissionModule() { }

    public static string Id => "I18n";
    public static string Label => "Traducciones";
    public static string? Description => "Textos multi-idioma de los catálogos.";
    public static int Order => 40;
    public static string? IconKey => "translate";
    public static string? RouteKey => "translations";
}
