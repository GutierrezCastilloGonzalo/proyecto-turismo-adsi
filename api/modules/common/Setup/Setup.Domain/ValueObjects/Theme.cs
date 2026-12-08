namespace Setup.Domain.ValueObjects;

public record Theme(
    string PrimaryColor,
    string? SecondaryColor = null,
    string? AccentColor = null,
    string? HeadingColor = null,
    string? TextColor = null
);
