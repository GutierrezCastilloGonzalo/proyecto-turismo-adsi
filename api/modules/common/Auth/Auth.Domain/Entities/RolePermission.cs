namespace Auth.Domain.Entities;

/// <summary>Permiso concedido a un rol en formato Resource:Action.</summary>
public class RolePermission
{
    public Guid RoleId { get; private set; }
    public string Resource { get; private set; } = null!;
    public string Action { get; private set; } = null!;

    public string Key => $"{Resource}:{Action}";

    private RolePermission() { }

    public RolePermission(Guid roleId, string resource, string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        RoleId = roleId;
        Resource = resource.Trim();
        Action = action.Trim();
    }
}
