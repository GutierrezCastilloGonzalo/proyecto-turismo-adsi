using System.Security.Claims;
using Setup.Infrastructure.Context;

namespace TourismHub.Api.Middleware;

public class UserContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CurrentUserContext userContext)
    {
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var accountIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(accountIdClaim, out var accountId))
            {
                var email = context.User.FindFirstValue(ClaimTypes.Email);
                var roles = context.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
                var fullName = context.User.FindFirstValue(ClaimTypes.Name);

                userContext.Populate(accountId, email, roles, fullName);
            }
        }

        await next(context);
    }
}

public static class UserContextMiddlewareExtensions
{
    public static IApplicationBuilder UseUserContext(this IApplicationBuilder app) =>
        app.UseMiddleware<UserContextMiddleware>();
}
