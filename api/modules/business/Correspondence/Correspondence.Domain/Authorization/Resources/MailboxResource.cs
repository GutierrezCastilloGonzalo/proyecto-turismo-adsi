using Auth.Domain.Authorization;

namespace Correspondence.Domain.Authorization.Resources;

/// <summary>
/// Autoservicio: cada asesor gestiona únicamente su propio buzón (el controller lo escopea
/// por AccountId del JWT). El permiso solo protege que la funcionalidad esté habilitada
/// para el rol; no existe una vista "ver cualquier buzón" en esta fase.
/// </summary>
[PermissionDisplay("Buzón de correo", "Conectar y usar el propio buzón de correo (Gmail)")]
public sealed class MailboxResource : IResourceDefinition, IModuleScopedResource
{
    private MailboxResource() { }

    public static string ResourceName => "Mailbox";
    public static string Module => CorrespondencePermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Usar buzón propio")]
        public const string ManageOwn = "ManageOwn";
    }
}
