namespace Auth.Domain.Authorization;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Field,
    AllowMultiple = false,
    Inherited = false
)]
public sealed class PermissionDisplayAttribute(string name, string? description = null) : Attribute
{
    public string Name { get; } = name;
    public string? Description { get; } = description;
}
