using Assistant.Domain.Authorization;
using Auth.Domain.Authorization;

namespace Assistant.Domain.Authorization.Resources;

[PermissionDisplay("Asistente", "Asistente conversacional de solo lectura sobre la app")]
public sealed class AssistantResource : IResourceDefinition, IModuleScopedResource
{
    private AssistantResource() { }

    public static string ResourceName => "Assistant";
    public static string Module => AssistantPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Usar el asistente")]
        public const string UseChat = "UseChat";
    }
}
