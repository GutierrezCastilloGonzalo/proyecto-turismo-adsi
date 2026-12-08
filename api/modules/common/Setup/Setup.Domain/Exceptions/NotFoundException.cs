namespace Setup.Domain.Exceptions;

public class NotFoundException(string message, string? title = null) : Exception(message)
{
    public string? Title { get; } = title;

    public static NotFoundException For<T>(Guid id) =>
        new($"{typeof(T).Name} con Id '{id}' no fue encontrado.");

    public static NotFoundException For<T>(string identifier) =>
        new($"{typeof(T).Name} '{identifier}' no fue encontrado.");
}
