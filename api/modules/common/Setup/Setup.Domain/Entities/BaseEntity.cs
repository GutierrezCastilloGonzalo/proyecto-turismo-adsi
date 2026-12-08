namespace Setup.Domain.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public bool IsActive { get; protected set; } = true;
    public DateTimeOffset CreatedAt { get; protected set; }
    public DateTimeOffset? UpdatedAt { get; protected set; }
    public DateTimeOffset? DeletedAt { get; protected set; }

    public void TouchUpdatedAt(DateTimeOffset? at = null) =>
        UpdatedAt = at ?? DateTimeOffset.UtcNow;

    public virtual void SoftDelete()
    {
        IsActive = false;
        DeletedAt = DateTimeOffset.UtcNow;
    }

    public virtual void Restore()
    {
        IsActive = true;
        DeletedAt = null;
    }
}
