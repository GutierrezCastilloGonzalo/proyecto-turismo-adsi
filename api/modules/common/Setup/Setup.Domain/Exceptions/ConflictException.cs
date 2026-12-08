namespace Setup.Domain.Exceptions;

public class ConflictException(string message, string? title = null) : Exception(message)
{
    public string? Title { get; } = title;
}
