namespace TourismHub.Infrastructure.Outbox;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    public bool Enabled { get; init; } = true;
    public int PollIntervalSeconds { get; init; } = 5;
}
