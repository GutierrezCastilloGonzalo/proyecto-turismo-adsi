namespace Auth.Domain.Authorization;

/// <summary>
/// Vincula un <see cref="IResourceDefinition"/> a un <see cref="IPermissionModule"/> (docs/Auth).
/// </summary>
public interface IModuleScopedResource
{
    static abstract string Module { get; }
}
