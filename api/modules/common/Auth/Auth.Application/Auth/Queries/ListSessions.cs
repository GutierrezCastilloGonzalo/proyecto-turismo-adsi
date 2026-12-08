using Auth.Application.Dtos;
using Auth.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Queries;

public sealed record ListSessionsQuery(Guid AccountId, Guid? CurrentSessionId)
    : IRequest<IReadOnlyList<SessionListItem>>;

public sealed class ListSessionsHandler(IRepository<Session> sessions)
    : IRequestHandler<ListSessionsQuery, IReadOnlyList<SessionListItem>>
{
    public async Task<IReadOnlyList<SessionListItem>> Handle(
        ListSessionsQuery request,
        CancellationToken ct
    )
    {
        var list = await sessions
            .Query()
            .Where(s =>
                s.AccountId == request.AccountId
                && s.IsActive
                && s.RevokedAt == null
                && s.ExpiresAt > DateTimeOffset.UtcNow
            )
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SessionListItem(
                s.Id,
                s.IpAddress,
                s.UserAgent,
                s.IsPersistent,
                s.CreatedAt,
                s.ExpiresAt,
                request.CurrentSessionId != null && s.Id == request.CurrentSessionId.Value
            ))
            .ToListAsync(ct);

        return list;
    }
}
