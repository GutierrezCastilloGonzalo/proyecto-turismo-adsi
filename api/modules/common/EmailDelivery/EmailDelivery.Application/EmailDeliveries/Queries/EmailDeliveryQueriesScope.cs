using EmailDelivery.Domain.Entities;
using Setup.Domain.Context;

namespace EmailDelivery.Application.EmailDeliveries.Queries;

public static class EmailDeliveryQueryScopeExtensions
{
    public static IQueryable<EmailOutboxMessage> Scope(
        this IQueryable<EmailOutboxMessage> query,
        ICurrentUserContext context
    )
    {
        return query;
    }
}
