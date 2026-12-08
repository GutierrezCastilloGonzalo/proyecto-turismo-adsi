using System.Linq.Expressions;

namespace Setup.Domain.ValueObjects;

public enum LockStrategy
{
    /// <summary>Listed fields ARE locked, unlisted fields are free.</summary>
    Pick,

    /// <summary>Listed fields are FREE, unlisted fields are locked.</summary>
    Omit,
}

/// <summary>
/// Value object that defines which fields are locked and whether delete/archive is prevented.
/// Used at two levels:
/// 1. Computed (EntityLock override) — applies to ALL records of an entity type
/// 2. Persisted (LockConfig jsonb) — applies to specific records
/// </summary>
public record LockConfiguration
{
    public LockStrategy Strategy { get; init; } = LockStrategy.Pick;
    public List<string> Fields { get; init; } = [];
    public bool PreventDelete { get; init; }
    public bool PreventArchive { get; init; }

    /// <summary>
    /// Per-field blocked values. A field can be free (not locked) but still
    /// restrict certain values. Values are stored as strings (via ToString()).
    /// Example: Status is free for activation but blocked for "Cancelled".
    /// </summary>
    public Dictionary<string, List<string>>? BlockedValues { get; init; }

    /// <summary>No lock — default value for EntityLock override.</summary>
    public static readonly LockConfiguration None = new();

    /// <summary>Start building a lock configuration for a specific entity type.</summary>
    public static LockConfigurationBuilder<T> For<T>() => new();

    /// <summary>Lock everything (omit nothing).</summary>
    public static LockConfiguration All(bool preventDelete = true, bool preventArchive = true) =>
        new()
        {
            Strategy = LockStrategy.Omit,
            Fields = [],
            PreventDelete = preventDelete,
            PreventArchive = preventArchive,
        };

    // ── Fluent lifecycle ──

    /// <summary>Prevent physical deletion of this record.</summary>
    public LockConfiguration PreventDeletion() => this with { PreventDelete = true };

    /// <summary>Prevent archiving (soft delete) of this record.</summary>
    public LockConfiguration PreventArchiving() => this with { PreventArchive = true };

    /// <summary>Prevent both deletion and archiving of this record.</summary>
    public LockConfiguration PreventDeletionAndArchiving() =>
        this with
        {
            PreventDelete = true,
            PreventArchive = true,
        };

    // ── Query ──

    public bool IsFieldLocked(string fieldName) =>
        Strategy switch
        {
            LockStrategy.Pick => Fields.Contains(fieldName),
            LockStrategy.Omit => !Fields.Contains(fieldName),
            _ => false,
        };

    /// <summary>
    /// Checks if a specific value is blocked for a field.
    /// Use for fields that are free (not locked) but restrict certain transitions.
    /// </summary>
    public bool IsValueBlocked(string fieldName, string? value) =>
        value is not null
        && BlockedValues is not null
        && BlockedValues.TryGetValue(fieldName, out var blocked)
        && blocked.Contains(value);

    public bool HasFieldLocks => Strategy == LockStrategy.Omit || Fields.Count > 0;

    public bool HasBlockedValues => BlockedValues is not null && BlockedValues.Count > 0;
}

/// <summary>
/// Typed builder that ensures field names are compile-time validated via expressions.
///
/// <para>
/// <c>BlockValues</c> is the only accumulative method (returns <c>this</c>).
/// <c>Pick</c> and <c>Omit</c> are terminal — they produce a <c>LockConfiguration</c>
/// incorporating any previously accumulated blocked values.
/// </para>
/// </summary>
public class LockConfigurationBuilder<T>
{
    private Dictionary<string, List<string>>? _blockedValues;

    /// <summary>
    /// Block specific values for a field. The field remains free (not locked)
    /// but cannot be set to any of the blocked values.
    /// Values are compared via ToString(). Call before Pick/Omit.
    /// </summary>
    public LockConfigurationBuilder<T> BlockValues<TProp>(
        Expression<Func<T, TProp>> fieldSelector,
        params TProp[] values
    )
    {
        _blockedValues ??= new();
        var fieldName = ExtractFieldName(fieldSelector);
        _blockedValues[fieldName] = values.Select(v => v?.ToString() ?? "").ToList();
        return this;
    }

    /// <summary>Pick: listed fields are locked, rest is free.</summary>
    public LockConfiguration Pick(params Expression<Func<T, object?>>[] fieldSelectors) =>
        new()
        {
            Strategy = LockStrategy.Pick,
            Fields = fieldSelectors.Select(ExtractFieldName).ToList(),
            BlockedValues = _blockedValues,
        };

    /// <summary>Omit: listed fields are free, rest is locked.</summary>
    public LockConfiguration Omit(params Expression<Func<T, object?>>[] fieldSelectors) =>
        new()
        {
            Strategy = LockStrategy.Omit,
            Fields = fieldSelectors.Select(ExtractFieldName).ToList(),
            BlockedValues = _blockedValues,
        };

    private static string ExtractFieldName(Expression expression)
    {
        if (expression is UnaryExpression { NodeType: ExpressionType.Convert } unary)
            expression = unary.Operand;

        if (expression is MemberExpression member)
            return member.Member.Name;

        throw new ArgumentException(
            $"Expression must be a property accessor (e.g. x => x.Name), got: {expression}"
        );
    }

    private static string ExtractFieldName<TProp>(Expression<Func<T, TProp>> selector) =>
        ExtractFieldName(selector.Body);

    private static string ExtractFieldName(Expression<Func<T, object?>> selector) =>
        ExtractFieldName(selector.Body);
}
