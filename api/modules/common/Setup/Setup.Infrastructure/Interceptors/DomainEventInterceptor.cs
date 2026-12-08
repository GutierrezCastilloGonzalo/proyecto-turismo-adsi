using MediatR;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Setup.Application.Common;
using Setup.Domain.Entities;
using Setup.Domain.Events;

namespace Setup.Infrastructure.Interceptors;

public class DomainEventInterceptor(IMediator mediator, IPostCommitEventBuffer buffer)
    : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is not null)
        {
            var events = eventData
                .Context.ChangeTracker.Entries<AggregateRoot>()
                .SelectMany(e => e.Entity.PullDomainEvents())
                .ToList();

            foreach (var domainEvent in events.Where(e => e is IPreCommitDomainEvent))
                await mediator.Publish(domainEvent, cancellationToken);

            foreach (var domainEvent in events.Where(e => e is not IPreCommitDomainEvent))
                buffer.Enqueue(domainEvent);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        var hasOuterTransaction = eventData.Context?.Database.CurrentTransaction is not null;
        if (!hasOuterTransaction)
        {
            var events = buffer.Drain();
            foreach (var domainEvent in events)
                await mediator.Publish(domainEvent, cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }
}
