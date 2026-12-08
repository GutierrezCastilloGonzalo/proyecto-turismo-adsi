namespace Setup.Domain.Attributes;

/// <summary>
/// Marks a property to be excluded from the audit trail (TrackedChange diffs).
/// Use on internal FK fields, navigation IDs, or computed columns that produce noise.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditIgnoreAttribute : Attribute;
