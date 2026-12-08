namespace Notifications.Infrastructure.Options;

public sealed class WebPushOptions
{
    public required string PublicKey { get; init; }
    public required string PrivateKey { get; init; }
    public required string Subject { get; init; }
}
