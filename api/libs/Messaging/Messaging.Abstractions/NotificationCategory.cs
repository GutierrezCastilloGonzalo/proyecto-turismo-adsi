using Setup.Domain.ValueObjects;

namespace Messaging.Abstractions;

/// <summary>
/// Categorizes notifications by module/submodule. Each entity that implements
/// <c>IBroadcastable</c> can declare its notification category. Multiple entities
/// may share the same category (e.g., Sale and Invoice → "Sales").
/// </summary>
/// <param name="Code">English code used in API and persistence (e.g., "Enrollments").</param>
/// <param name="Label">Localized label with grammatical variants.</param>
public sealed record NotificationCategory(string Code, WordForms Label);
