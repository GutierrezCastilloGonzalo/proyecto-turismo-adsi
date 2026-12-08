using Microsoft.AspNetCore.Authorization;

namespace Auth.Api.Authorization;

public sealed class AuthorizePermissionAttribute : AuthorizeAttribute
{
    public AuthorizePermissionAttribute(string resource, string action)
        : base($"{PermissionAuthorizationPolicyProvider.PolicyPrefix}{resource}:{action}") { }
}
