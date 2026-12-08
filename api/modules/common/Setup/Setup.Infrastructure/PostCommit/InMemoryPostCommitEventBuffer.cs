using Setup.Application.Common;
using Setup.Domain.Events;

namespace Setup.Infrastructure.PostCommit;

public sealed class InMemoryPostCommitEventBuffer : IPostCommitEventBuffer
{
    private readonly List<IDomainEvent> _events = [];

    public void Enqueue(IDomainEvent @event) => _events.Add(@event);

    public IReadOnlyList<IDomainEvent> Drain()
    {
        var snapshot = _events.ToArray();
        _events.Clear();
        return snapshot;
    }

    public void Clear() => _events.Clear();
}
