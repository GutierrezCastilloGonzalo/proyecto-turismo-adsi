using Setup.Domain.ValueObjects;

namespace Setup.Domain.Attributes;

/// <summary>
/// Decorates a domain entity class with a human-readable label using WordForms.
///
/// Used by UI consumers (breadcrumbs, global search, audit feed, notifications)
/// and resolved at runtime by infrastructure code.
///
/// Intentionally decoupled from feature-specific auditing attributes — non-auditable
/// entities can still have a label.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class EntityLabelAttribute(string singular) : Attribute
{
    public string Singular { get; } = singular;
    public string? Plural { get; init; }
    public string? Icon { get; init; }

    public WordForms ToWordForms() => new(Singular) { Plural = Plural };
}
