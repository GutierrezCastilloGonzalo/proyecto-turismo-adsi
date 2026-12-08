using Messaging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Setup.Domain.Context;

namespace Messaging.Infrastructure;

public sealed class HttpContextNotificationContext(IHttpContextAccessor httpContextAccessor)
    : INotificationContext
{
    private ICurrentUserContext? UserContext =>
        httpContextAccessor.HttpContext?.RequestServices.GetService<ICurrentUserContext>();

    public Guid? ActorUserId => UserContext?.AccountId;
    public string? ActorFullName => UserContext?.FullName;
    public string? ActorEmail => UserContext?.Email;
    public string? ActorAlias => UserContext?.Alias;
    public string? ActorOrgArea => null;
    public Guid? ActiveBranchId => null;
    public bool IsAuthenticated => UserContext?.IsAuthenticated ?? false;
}
