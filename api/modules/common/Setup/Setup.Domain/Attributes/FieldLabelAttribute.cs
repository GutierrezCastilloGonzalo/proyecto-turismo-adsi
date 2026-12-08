using Setup.Domain.ValueObjects;

namespace Setup.Domain.Attributes;

/// <summary>
/// Decorates an entity property with a human-readable label using WordForms.
/// Used by LockConfiguration and the LockedFieldInterceptor for error messages.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class FieldLabelAttribute(string singular) : Attribute
{
    public string Singular { get; } = singular;
    public string? Plural { get; init; }

    public WordForms ToWordForms() => new(Singular) { Plural = Plural };
}
