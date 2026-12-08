using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>
/// Rol de aplicación. Vínculo cuenta↔rol vía <see cref="AccountRole"/>.
/// El rol <see cref="AdminRoleName"/> concede el wildcard sintético <see cref="AdminWildcardKey"/>.
/// </summary>
public class AppRole : AggregateRoot
{
    public const string AdminRoleName = "Superadmin";
    public const string AdminWildcardKey = "*:*";

    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public Guid? CreatedBy { get; private set; }

    private readonly List<RolePermission> _permissions = [];
    public IReadOnlyCollection<RolePermission> Permissions => _permissions.AsReadOnly();

    private AppRole() { }

    public AppRole(string name, string? description = null, Guid? createdBy = null)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(name),
            "El nombre del rol es obligatorio."
        );
        Name = name.Trim();
        Description = description?.Trim();
        CreatedBy = createdBy;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string name, string? description)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(name),
            "El nombre del rol es obligatorio."
        );
        Name = name.Trim();
        Description = description?.Trim();
        TouchUpdatedAt();
    }

    public void GrantPermission(string resource, string action)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(resource), "El resource es obligatorio.");
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(action), "La action es obligatoria.");

        if (_permissions.Any(p => p.Resource == resource && p.Action == action))
            return;

        _permissions.Add(new RolePermission(Id, resource.Trim(), action.Trim()));
        TouchUpdatedAt();
    }

    public void RevokePermission(string resource, string action)
    {
        var existing = _permissions.FirstOrDefault(p =>
            p.Resource == resource && p.Action == action
        );
        if (existing is null)
            return;
        _permissions.Remove(existing);
        TouchUpdatedAt();
    }

    public void ClearPermissions()
    {
        _permissions.Clear();
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
