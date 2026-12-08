using Auth.Domain.Authorization;

namespace Correspondence.Domain.Authorization;

public sealed class CorrespondencePermissionModule : IPermissionModule
{
    private CorrespondencePermissionModule() { }

    public static string Id => "Correspondence";
    public static string Label => "Correspondencia";
    public static string? Description =>
        "Buzón de correo conectado por el asesor y conversaciones con clientes.";
    public static int Order => 95;
    public static string? IconKey => "mail";
    public static string? RouteKey => "correspondence";
}
