using Messaging.Abstractions;

namespace Realtime.Abstractions;

/// <summary>
/// Marker interface for domain entities (typically <c>AggregateRoot</c>s, but any
/// <c>BaseEntity</c> works) that want to contribute to real-time cache invalidation.
///
/// <para>
/// When an entity implementing this interface is added, modified, or deleted in a
/// <c>SaveChanges</c> call, the Realtime interceptor collects its
/// <see cref="GetBroadcastPaths"/> and enqueues a single consolidated
/// <c>EntityChangedEvent</c> in the post-commit buffer. After the outer transaction
/// commits, all connected clients receive an <c>invalidate</c> SignalR message with
/// the union of paths — the frontend's <c>buildQueryKeyPredicate</c> invalidates
/// every TanStack Query whose path includes any of them.
/// </para>
///
/// <para>
/// Implementors should return API path substrings (typically constants from
/// <c>Setup.ApiPaths.ApiPaths</c>). Because the frontend matches via substring,
/// returning a base path like <c>"/api/sales"</c> invalidates every sub-route
/// (e.g. <c>/api/sales/{id}</c>, <c>/api/sales/beneficiary/{id}/debts</c>).
/// </para>
///
/// <para>
/// <b>Example:</b>
/// <code>
/// public class Sale : AggregateRoot, IBroadcastable
/// {
///     public IReadOnlyCollection&lt;string&gt; GetBroadcastPaths() => [ApiPaths.Sales];
///     public NotificationCategory? NotificationCategory => new("Sales", new("Venta") { Plural = "Ventas" });
/// }
/// </code>
/// </para>
///
/// <para>
/// <b>Where this interface lives:</b> intentionally in <c>Realtime.Abstractions</c>
/// (not <c>Setup.Domain</c>) to honor pay-for-what-you-use. An app that does not
/// install <c>libs/Realtime</c> does not carry the broadcasting concept. Domain
/// projects that want broadcasts take an explicit project reference on
/// <c>Realtime.Abstractions</c> — the coupling is localized and opt-in.
/// </para>
///
/// <para>
/// <b>Customization per operation:</b> this interface provides the DEFAULT
/// invalidation paths for every change on the entity. For operation-specific
/// extra paths (e.g. "when a sale is cancelled, also invalidate /api/reports"),
/// use <c>InvalidationPaths</c> in the domain event's <c>IMessagingEvent.BuildEffect()</c>.
/// Both mechanisms compose — the entity-level and event-level paths are broadcast
/// independently after the transaction commits.
/// </para>
/// </summary>
public interface IBroadcastable
{
    IReadOnlyCollection<string> GetBroadcastPaths();

    /// <summary>
    /// Notification category for this entity's notifications. Override to categorize
    /// notifications in the bell/inbox panel. Multiple entities may share the same category.
    /// Returns null by default (uncategorized).
    /// </summary>
    NotificationCategory? NotificationCategory => null;
}
