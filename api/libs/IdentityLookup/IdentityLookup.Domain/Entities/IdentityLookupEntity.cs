namespace IdentityLookup.Domain.Entities;

/// <summary>
/// Persistencia propia de la lib (mismas columnas que el kernel Setup, sin referenciarlo).
/// </summary>
public abstract class IdentityLookupEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public bool IsActive { get; protected set; } = true;
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; protected set; }
    public DateTimeOffset? DeletedAt { get; protected set; }

    public void TouchUpdatedAt(DateTimeOffset? at = null) =>
        UpdatedAt = at ?? DateTimeOffset.UtcNow;
}
