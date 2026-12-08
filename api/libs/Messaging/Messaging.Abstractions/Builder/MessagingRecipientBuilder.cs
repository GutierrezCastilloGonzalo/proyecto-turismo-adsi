using Setup.Domain.Actions;

namespace Messaging.Abstractions;

/// <summary>
/// Builder for Toast, Push, and Email recipients.
/// Each audience method has 3 overloads: string (fixed), Func (deferred), MessageContent (pre-built).
/// </summary>
public sealed class RecipientBuilder
{
    private readonly Guid _branchId;
    private readonly List<RecipientConfig> _recipients = [];

    internal RecipientBuilder(Guid branchId) => _branchId = branchId;

    // ── ToSelf ─────────────────────────────────────────────────────────

    public RecipientBuilder ToSelf(Severity severity, string message)
    {
        _recipients.Add(new(new Audience.Self(), severity, _ => new SimpleContent(message)));
        return this;
    }

    public RecipientBuilder ToSelf(Severity severity, Func<INotificationContext, string> message)
    {
        _recipients.Add(new(new Audience.Self(), severity, ctx => new SimpleContent(message(ctx))));
        return this;
    }

    public RecipientBuilder ToSelf(Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.Self(), severity, _ => content));
        return this;
    }

    // ── ToBranch ───────────────────────────────────────────────────────

    public RecipientBuilder ToBranch(Severity severity, string message)
    {
        _recipients.Add(
            new(new Audience.Branch(_branchId), severity, _ => new SimpleContent(message))
        );
        return this;
    }

    public RecipientBuilder ToBranch(Severity severity, Func<INotificationContext, string> message)
    {
        _recipients.Add(
            new(new Audience.Branch(_branchId), severity, ctx => new SimpleContent(message(ctx)))
        );
        return this;
    }

    public RecipientBuilder ToBranch(Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.Branch(_branchId), severity, _ => content));
        return this;
    }

    // ── ToBranchExceptSelf ─────────────────────────────────────────────

    public RecipientBuilder ToBranchExceptSelf(Severity severity, string message)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.Branch(_branchId), new Audience.Self()),
                severity,
                _ => new SimpleContent(message)
            )
        );
        return this;
    }

    public RecipientBuilder ToBranchExceptSelf(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.Branch(_branchId), new Audience.Self()),
                severity,
                ctx => new SimpleContent(message(ctx))
            )
        );
        return this;
    }

    public RecipientBuilder ToBranchExceptSelf(Severity severity, MessageContent content)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.Branch(_branchId), new Audience.Self()),
                severity,
                _ => content
            )
        );
        return this;
    }

    // ── ToBranchWithPermission ─────────────────────────────────────────
    //
    // Audiencia: usuarios que pueden actuar sobre (resource, action) en la
    // branch del builder. Útil para notificar a "los que tienen permiso de
    // gestionar TOECE en esta sede" sin enumerar IDs.

    public RecipientBuilder ToBranchWithPermission(
        string resource,
        string action,
        Severity severity,
        string message
    )
    {
        _recipients.Add(
            new(
                new Audience.Permission(_branchId, resource, action),
                severity,
                _ => new SimpleContent(message)
            )
        );
        return this;
    }

    public RecipientBuilder ToBranchWithPermission(
        string resource,
        string action,
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.Permission(_branchId, resource, action),
                severity,
                ctx => new SimpleContent(message(ctx))
            )
        );
        return this;
    }

    public RecipientBuilder ToBranchWithPermission(
        string resource,
        string action,
        Severity severity,
        MessageContent content
    )
    {
        _recipients.Add(
            new(new Audience.Permission(_branchId, resource, action), severity, _ => content)
        );
        return this;
    }

    public RecipientBuilder ToBranchWithPermission(
        string resource,
        string action,
        Severity severity,
        Func<INotificationContext, MessageContent> contentFactory
    )
    {
        _recipients.Add(
            new(new Audience.Permission(_branchId, resource, action), severity, contentFactory)
        );
        return this;
    }

    /// <summary>
    /// Misma audiencia que <c>ToBranchWithPermission</c> pero excluyendo al actor
    /// — útil cuando al autor se le manda un mensaje propio separado.
    /// </summary>
    public RecipientBuilder ToBranchWithPermissionExceptSelf(
        string resource,
        string action,
        Severity severity,
        Func<INotificationContext, MessageContent> contentFactory
    )
    {
        _recipients.Add(
            new(
                new Audience.Except(
                    new Audience.Permission(_branchId, resource, action),
                    new Audience.Self()
                ),
                severity,
                contentFactory
            )
        );
        return this;
    }

    // ── ToAll ──────────────────────────────────────────────────────────

    public RecipientBuilder ToAll(Severity severity, string message)
    {
        _recipients.Add(new(new Audience.AllUsers(), severity, _ => new SimpleContent(message)));
        return this;
    }

    public RecipientBuilder ToAll(Severity severity, Func<INotificationContext, string> message)
    {
        _recipients.Add(
            new(new Audience.AllUsers(), severity, ctx => new SimpleContent(message(ctx)))
        );
        return this;
    }

    public RecipientBuilder ToAll(Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.AllUsers(), severity, _ => content));
        return this;
    }

    // ── ToAllExceptSelf ────────────────────────────────────────────────

    public RecipientBuilder ToAllExceptSelf(Severity severity, string message)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.AllUsers(), new Audience.Self()),
                severity,
                _ => new SimpleContent(message)
            )
        );
        return this;
    }

    public RecipientBuilder ToAllExceptSelf(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.AllUsers(), new Audience.Self()),
                severity,
                ctx => new SimpleContent(message(ctx))
            )
        );
        return this;
    }

    public RecipientBuilder ToAllExceptSelf(Severity severity, MessageContent content)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.AllUsers(), new Audience.Self()),
                severity,
                _ => content
            )
        );
        return this;
    }

    // ── ToUser ─────────────────────────────────────────────────────────

    public RecipientBuilder ToUser(Guid userId, Severity severity, string message)
    {
        _recipients.Add(
            new(new Audience.SpecificUser(userId), severity, _ => new SimpleContent(message))
        );
        return this;
    }

    public RecipientBuilder ToUser(
        Guid userId,
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(new Audience.SpecificUser(userId), severity, ctx => new SimpleContent(message(ctx)))
        );
        return this;
    }

    public RecipientBuilder ToUser(Guid userId, Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.SpecificUser(userId), severity, _ => content));
        return this;
    }

    // ── Full custom ────────────────────────────────────────────────────

    public RecipientBuilder To(
        Audience audience,
        Severity severity,
        Func<INotificationContext, MessageContent> content
    )
    {
        _recipients.Add(new(audience, severity, content));
        return this;
    }

    // ── Action modifier ────────────────────────────────────────────────

    /// <summary>Attaches an action to the last-added recipient.</summary>
    public RecipientBuilder WithAction(ClientUserAction action)
    {
        if (_recipients.Count > 0)
            _recipients[^1] = _recipients[^1] with { Action = action };
        return this;
    }

    internal IReadOnlyList<RecipientConfig> Build() => _recipients;
}

/// <summary>
/// Builder for Persistent (bell) channel recipients. Category is set at
/// construction and applied to all recipients. Each audience method has 3
/// overloads: string (fixed), Func (deferred), MessageContent (pre-built).
/// </summary>
public sealed class PersistentRecipientBuilder
{
    private readonly Guid _branchId;
    private readonly NotificationCategory _category;
    private readonly List<PersistentRecipientConfig> _recipients = [];

    internal PersistentRecipientBuilder(Guid branchId, NotificationCategory category)
    {
        _branchId = branchId;
        _category = category;
    }

    // ── ToSelf ─────────────────────────────────────────────────────────

    public PersistentRecipientBuilder ToSelf(Severity severity, string message)
    {
        _recipients.Add(
            new(new Audience.Self(), severity, _ => new SimpleContent(message), _category)
        );
        return this;
    }

    public PersistentRecipientBuilder ToSelf(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(new Audience.Self(), severity, ctx => new SimpleContent(message(ctx)), _category)
        );
        return this;
    }

    public PersistentRecipientBuilder ToSelf(Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.Self(), severity, _ => content, _category));
        return this;
    }

    // ── ToBranch ───────────────────────────────────────────────────────

    public PersistentRecipientBuilder ToBranch(Severity severity, string message)
    {
        _recipients.Add(
            new(
                new Audience.Branch(_branchId),
                severity,
                _ => new SimpleContent(message),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToBranch(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.Branch(_branchId),
                severity,
                ctx => new SimpleContent(message(ctx)),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToBranch(Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.Branch(_branchId), severity, _ => content, _category));
        return this;
    }

    // ── ToBranchExceptSelf ─────────────────────────────────────────────

    public PersistentRecipientBuilder ToBranchExceptSelf(Severity severity, string message)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.Branch(_branchId), new Audience.Self()),
                severity,
                _ => new SimpleContent(message),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToBranchExceptSelf(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.Branch(_branchId), new Audience.Self()),
                severity,
                ctx => new SimpleContent(message(ctx)),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToBranchExceptSelf(Severity severity, MessageContent content)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.Branch(_branchId), new Audience.Self()),
                severity,
                _ => content,
                _category
            )
        );
        return this;
    }

    // ── ToBranchWithPermission ─────────────────────────────────────────

    public PersistentRecipientBuilder ToBranchWithPermission(
        string resource,
        string action,
        Severity severity,
        Func<INotificationContext, MessageContent> contentFactory
    )
    {
        _recipients.Add(
            new(
                new Audience.Permission(_branchId, resource, action),
                severity,
                contentFactory,
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToBranchWithPermission(
        string resource,
        string action,
        Severity severity,
        MessageContent content
    )
    {
        _recipients.Add(
            new(
                new Audience.Permission(_branchId, resource, action),
                severity,
                _ => content,
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToBranchWithPermissionExceptSelf(
        string resource,
        string action,
        Severity severity,
        Func<INotificationContext, MessageContent> contentFactory
    )
    {
        _recipients.Add(
            new(
                new Audience.Except(
                    new Audience.Permission(_branchId, resource, action),
                    new Audience.Self()
                ),
                severity,
                contentFactory,
                _category
            )
        );
        return this;
    }

    // ── ToAll ──────────────────────────────────────────────────────────

    public PersistentRecipientBuilder ToAll(Severity severity, string message)
    {
        _recipients.Add(
            new(new Audience.AllUsers(), severity, _ => new SimpleContent(message), _category)
        );
        return this;
    }

    public PersistentRecipientBuilder ToAll(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.AllUsers(),
                severity,
                ctx => new SimpleContent(message(ctx)),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToAll(Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.AllUsers(), severity, _ => content, _category));
        return this;
    }

    // ── ToAllExceptSelf ────────────────────────────────────────────────

    public PersistentRecipientBuilder ToAllExceptSelf(Severity severity, string message)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.AllUsers(), new Audience.Self()),
                severity,
                _ => new SimpleContent(message),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToAllExceptSelf(
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.AllUsers(), new Audience.Self()),
                severity,
                ctx => new SimpleContent(message(ctx)),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToAllExceptSelf(Severity severity, MessageContent content)
    {
        _recipients.Add(
            new(
                new Audience.Except(new Audience.AllUsers(), new Audience.Self()),
                severity,
                _ => content,
                _category
            )
        );
        return this;
    }

    // ── ToUser ─────────────────────────────────────────────────────────

    public PersistentRecipientBuilder ToUser(Guid userId, Severity severity, string message)
    {
        _recipients.Add(
            new(
                new Audience.SpecificUser(userId),
                severity,
                _ => new SimpleContent(message),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToUser(
        Guid userId,
        Severity severity,
        Func<INotificationContext, string> message
    )
    {
        _recipients.Add(
            new(
                new Audience.SpecificUser(userId),
                severity,
                ctx => new SimpleContent(message(ctx)),
                _category
            )
        );
        return this;
    }

    public PersistentRecipientBuilder ToUser(Guid userId, Severity severity, MessageContent content)
    {
        _recipients.Add(new(new Audience.SpecificUser(userId), severity, _ => content, _category));
        return this;
    }

    // ── Full custom ────────────────────────────────────────────────────

    public PersistentRecipientBuilder To(
        Audience audience,
        Severity severity,
        Func<INotificationContext, MessageContent> content
    )
    {
        _recipients.Add(new(audience, severity, content, _category));
        return this;
    }

    // ── Metadata modifiers (apply to the last-added recipient) ─────────

    public PersistentRecipientBuilder WithAction(ClientUserAction action)
    {
        if (_recipients.Count > 0)
            _recipients[^1] = _recipients[^1] with { Action = action };
        return this;
    }

    public PersistentRecipientBuilder WithPriority(NotificationPriority priority)
    {
        if (_recipients.Count > 0)
            _recipients[^1] = _recipients[^1] with { Priority = priority };
        return this;
    }

    public PersistentRecipientBuilder WithType(NotificationType type)
    {
        if (_recipients.Count > 0)
            _recipients[^1] = _recipients[^1] with { Type = type };
        return this;
    }

    internal IReadOnlyList<PersistentRecipientConfig> Build() => _recipients;
}
