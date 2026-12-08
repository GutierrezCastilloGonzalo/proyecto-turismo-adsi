namespace Auth.Domain.Authorization;

/// <summary>
/// Contrato marcador para definiciones de recurso.
/// Cada recurso es una clase sealed con ctor privado y <c>Actions</c> anidada.
/// </summary>
public interface IResourceDefinition
{
    static abstract string ResourceName { get; }
}
