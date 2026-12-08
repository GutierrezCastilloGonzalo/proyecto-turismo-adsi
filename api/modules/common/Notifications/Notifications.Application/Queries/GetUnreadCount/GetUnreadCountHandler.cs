using MediatR;
using Microsoft.EntityFrameworkCore;
using Notifications.Application.Dtos;
using Notifications.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Context;

namespace Notifications.Application.Queries.GetUnreadCount;

public sealed class GetUnreadCountHandler(
    INotificationRepository repo,
    ICurrentUserContext userContext
) : IRequestHandler<GetUnreadCountQuery, UnreadCountResponse>
{
    public async Task<UnreadCountResponse> Handle(GetUnreadCountQuery request, CancellationToken ct)
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        var count = await repo.Query().CountAsync(n => n.AccountId == accountId && !n.IsRead, ct);
        return new UnreadCountResponse(count);
    }
}
