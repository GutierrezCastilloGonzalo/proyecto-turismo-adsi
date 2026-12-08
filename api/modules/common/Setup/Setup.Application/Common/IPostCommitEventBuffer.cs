using Setup.Domain.Events;

namespace Setup.Application.Common;

/// <summary>
/// Scoped (per-request) outbox for post-commit domain events.
/// </summary>
public interface IPostCommitEventBuffer
{
    void Enqueue(IDomainEvent @event);
    IReadOnlyList<IDomainEvent> Drain();
    void Clear();
}
