namespace Messaging.Abstractions;

/// <summary>
/// Translates an <see cref="Audience"/> value into a <see cref="ResolvedAudience"/>
/// containing SignalR group names and excluded connection IDs.
/// </summary>
public interface IAudienceResolver
{
    Task<ResolvedAudience> ResolveAsync(
        Audience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    );
}
