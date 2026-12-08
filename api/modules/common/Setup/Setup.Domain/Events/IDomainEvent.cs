using MediatR;

namespace Setup.Domain.Events;

public interface IDomainEvent : INotification;

public interface IPreCommitDomainEvent : IDomainEvent;

/// <summary>
/// Domain event que se publica en outbox con type estable y clave de dedupe.
/// </summary>
public interface IOutboxContract : IDomainEvent
{
    string OutboxType { get; }
    string? DeduplicationKey { get; }
}

public abstract record DomainEvent : IDomainEvent;

public abstract record PreCommitDomainEvent : IPreCommitDomainEvent;
