using Auth.Domain.Authorization;
using People.Domain.Authorization;

namespace People.Domain.Authorization.Resources;

[PermissionDisplay("Personas", "Ficha civil compartida (identidad, direcciones y contactos)")]
public sealed class PersonResource : IResourceDefinition, IModuleScopedResource
{
    private PersonResource() { }

    public static string ResourceName => "Person";
    public static string Module => PeoplePermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver personas")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear persona")]
        public const string Create = "Create";

        [PermissionDisplay("Editar persona")]
        public const string Update = "Update";
    }
}
