namespace Realtime.Abstractions.Payloads;

/// <summary>
/// Wire payload delivered to the frontend on the <c>"invalidate"</c> SignalR method.
/// The frontend uses <see cref="Paths"/> to invalidate TanStack Query keys via
/// substring matching.
/// </summary>
public sealed record InvalidatePayload(IReadOnlyCollection<string> Paths);
