namespace Storage.Domain;

/// <summary>
/// Marks an entity that stores files in external storage.
/// Declares the <b>shallowest</b> (base) storage path; per-property relative paths and
/// constraints live in <see cref="Attributes.FileConfigAttribute"/>.
/// </summary>
public interface IFileStorable
{
    /// <summary>
    /// Base (shallowest) storage path for this entity type — analogous to a controller's
    /// class-level route. May contain the <c>{id}</c> placeholder <b>only when the entity
    /// id is the shallowest scope</b> (e.g. <c>"people/{id}"</c>); otherwise omit it and
    /// place <c>{id}</c>/relative segments in the property's
    /// <see cref="Attributes.FileConfigAttribute.PathSuffix"/>. The <c>{id}</c> placeholder
    /// is substituted at runtime over the full composed path (base + suffix).
    /// </summary>
    static abstract string StorageBasePath { get; }
}
