namespace Auth.Application.Options;

public sealed class AuthCookieOptions
{
    public const string SectionName = "Cookie";

    public string Name { get; set; } = "tourism-hub.session";
    public bool Secure { get; set; }
    public string SameSite { get; set; } = "Lax";
    public string? Domain { get; set; }
    public int SessionLifetimeMinutes { get; set; } = 60;
    public int RememberMeLifetimeDays { get; set; } = 30;
    public int AbsoluteSessionLengthDays { get; set; } = 90;

    public TimeSpan SessionLifetime => TimeSpan.FromMinutes(SessionLifetimeMinutes);
    public TimeSpan RememberMeLifetime => TimeSpan.FromDays(RememberMeLifetimeDays);
    public TimeSpan AbsoluteSessionLength => TimeSpan.FromDays(AbsoluteSessionLengthDays);

    public TimeSpan LifetimeFor(bool remember) => remember ? RememberMeLifetime : SessionLifetime;
}
