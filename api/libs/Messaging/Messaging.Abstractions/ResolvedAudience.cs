namespace Messaging.Abstractions;

/// <summary>
/// Result of resolving an <see cref="Audience"/> into concrete SignalR group
/// names and optionally excluded connection IDs (for <see cref="Audience.Except"/>).
/// </summary>
public sealed record ResolvedAudience(
    IReadOnlyCollection<string> Groups,
    IReadOnlyCollection<string> ExcludedConnectionIds
);
