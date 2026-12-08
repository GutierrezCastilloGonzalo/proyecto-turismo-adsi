using Auth.Domain.Authorization;

namespace People.Domain.Authorization;

public sealed class PeoplePermissionModule : IPermissionModule
{
    private PeoplePermissionModule() { }

    public static string Id => "People";
    public static string Label => "Personas";
    public static string? Description =>
        "Ficha civil (natural / jurídica), direcciones y contactos.";
    public static int Order => 25;
    public static string? IconKey => "users";
    public static string? RouteKey => null;
}
