using System.Data.Common;
using MediatR;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Common;
using Setup.Domain.Events;

namespace Setup.Infrastructure.Interceptors;

public class PostCommitTransactionInterceptor(
    IServiceScopeFactory scopeFactory,
    IPostCommitEventBuffer buffer
) : DbTransactionInterceptor
{
    public override async Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        var events = ConsolidateEvents(buffer.Drain());

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        foreach (var domainEvent in events)
            await mediator.Publish(domainEvent, cancellationToken);

        await base.TransactionCommittedAsync(transaction, eventData, cancellationToken);
    }

    public override Task TransactionRolledBackAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        buffer.Clear();
        return base.TransactionRolledBackAsync(transaction, eventData, cancellationToken);
    }

    public override void TransactionCommitted(
        DbTransaction transaction,
        TransactionEndEventData eventData
    )
    {
        var events = ConsolidateEvents(buffer.Drain());

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        foreach (var domainEvent in events)
            mediator.Publish(domainEvent).GetAwaiter().GetResult();

        base.TransactionCommitted(transaction, eventData);
    }

    public override void TransactionRolledBack(
        DbTransaction transaction,
        TransactionEndEventData eventData
    )
    {
        buffer.Clear();
        base.TransactionRolledBack(transaction, eventData);
    }

    private static IReadOnlyList<IDomainEvent> ConsolidateEvents(IReadOnlyList<IDomainEvent> events)
    {
        HashSet<string>? consolidatedPaths = null;
        List<IDomainEvent>? result = null;

        foreach (var evt in events)
        {
            if (evt is IEntityChangedEvent changed)
            {
                consolidatedPaths ??= new HashSet<string>(StringComparer.Ordinal);
                foreach (var path in changed.Paths)
                    consolidatedPaths.Add(path);
            }
            else
            {
                result ??= new List<IDomainEvent>(events.Count);
                result.Add(evt);
            }
        }

        if (consolidatedPaths is null)
            return events;

        result ??= new List<IDomainEvent>(events.Count);
        result.Add(new ConsolidatedEntityChangedEvent(consolidatedPaths.ToArray()));
        return result;
    }
}
