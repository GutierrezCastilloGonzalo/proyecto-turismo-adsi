namespace Setup.Domain.Attributes;

/// <summary>
/// Decorates an enum property with a reference to its companion Value Object type
/// so the audit trail can translate raw enum values into human-readable labels.
/// The VO type must have a static <c>From(TEnum value)</c> method and a
/// <c>Label</c> property with a <c>Singular</c> string.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class EnumLabelAttribute(Type voType) : Attribute
{
    public Type VoType { get; } = voType;
}
