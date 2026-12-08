using Auth.Domain.Authorization;

namespace Assistant.Domain.Authorization;

public sealed class AssistantPermissionModule : IPermissionModule
{
    private AssistantPermissionModule() { }

    public static string Id => "Assistant";
    public static string Label => "Asistente";
    public static string? Description => "Asistente conversacional con acceso de solo lectura.";
    public static int Order => 90;
    public static string? IconKey => "sparkles";
    public static string? RouteKey => null;
}
