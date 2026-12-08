namespace IdentityLookup.Domain.ValueObjects;

public record WordForms(string Singular)
{
    public string? Plural { get; init; }
    public string? Adjective { get; init; }
    public string? Abbreviation { get; init; }
    public string? Action { get; init; }
    public string? PastParticiple { get; init; }
}
