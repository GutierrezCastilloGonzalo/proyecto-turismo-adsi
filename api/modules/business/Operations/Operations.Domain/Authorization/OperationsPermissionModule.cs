using Auth.Domain.Authorization;

namespace Operations.Domain.Authorization;

public sealed class OperationsPermissionModule : IPermissionModule
{
    private OperationsPermissionModule() { }

    public static string Id => "Operations";
    public static string Label => "Operaciones";
    public static string? Description => "Salidas grupales de tours y su ejecución operativa.";
    public static int Order => 50;
    public static string? IconKey => "calendar-check";
    public static string? RouteKey => "operations";
}
