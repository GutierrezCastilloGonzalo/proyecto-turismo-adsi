namespace Messaging.Abstractions;

/// <summary>
/// Persists a message in the entity timeline (chatter). Creates a
/// <c>TrackedChange</c> entry with <c>Type = Note</c> (user message)
/// or <c>Type = System</c> (automated message).
/// </summary>
public interface ITrackerMessageSink
{
    /// <summary>
    /// Persists a chatter entry. The actor is resolved automatically from the
    /// current user context — callers don't need to pass user info explicitly.
    /// </summary>
    /// <param name="entityType">The type identifier of the aggregate entity.</param>
    /// <param name="entityId">The unique identifier of the target entity.</param>
    /// <param name="content">The message content to persist.</param>
    /// <param name="isSystem">Indicates whether the message is an automated system message.</param>
    /// <param name="isEditable">Indicates whether the message can be edited later.</param>
    /// <param name="isDeletable">Indicates whether the message can be deleted.</param>
    /// <param name="flushChanges">
    /// When <c>false</c>, only enqueues the row; the caller must call
    /// <c>SaveChangesAsync</c> on the same unit of work (batch timeline writes and avoid
    /// extra round-trips that can surface as concurrency conflicts on some aggregates).
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    Task PersistAsync(
        string entityType,
        Guid entityId,
        MessageContent content,
        bool isSystem = false,
        bool isEditable = false,
        bool isDeletable = false,
        bool flushChanges = true,
        CancellationToken ct = default
    );
}
