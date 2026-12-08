namespace Setup.Domain.Events;

/// <summary>
/// Marker for domain events that carry cache invalidation paths.
/// </summary>
public interface IEntityChangedEvent : IDomainEvent
{
    IReadOnlyCollection<string> Paths { get; }
}

/// <summary>
/// Consolidated invalidation event created by the post-commit interceptor.
/// </summary>
public sealed record ConsolidatedEntityChangedEvent(IReadOnlyCollection<string> Paths)
    : DomainEvent,
        IEntityChangedEvent;
