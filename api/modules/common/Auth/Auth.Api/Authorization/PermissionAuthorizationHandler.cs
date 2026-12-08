using Auth.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Auth.Api.Authorization;

public sealed class PermissionAuthorizationHandler : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        if (context.Resource is not HttpContext httpContext)
            return Task.CompletedTask;

        var permissions = httpContext.Items["permissions"] as HashSet<string>;
        if (permissions is null)
            return Task.CompletedTask;

        var isAdmin = permissions.Contains(AppRole.AdminWildcardKey);

        foreach (var requirement in context.PendingRequirements)
        {
            if (isAdmin && requirement is PermissionRequirement)
            {
                context.Succeed(requirement);
                continue;
            }

            if (requirement is PermissionRequirement perm && permissions.Contains(perm.Key))
            {
                context.Succeed(perm);
            }
        }

        return Task.CompletedTask;
    }
}
