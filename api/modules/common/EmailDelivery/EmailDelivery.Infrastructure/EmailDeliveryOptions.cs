using System.ComponentModel.DataAnnotations;

namespace EmailDelivery.Infrastructure;

public sealed class EmailDeliveryOptions
{
    public const string SectionName = "EmailDelivery";

    public bool Enabled { get; init; } = true;

    [Range(1, 300)]
    public int PollIntervalSeconds { get; init; } = 2;

    [Range(1, 100)]
    public int BatchSize { get; init; } = 20;

    [Range(1, 20)]
    public int MaxAttempts { get; init; } = 6;

    [Range(1, 32)]
    public int MaxParallelSends { get; init; } = 4;

    [Range(1, 3_600)]
    public int BaseRetryDelaySeconds { get; init; } = 30;

    [Range(1, 86_400)]
    public int MaxRetryDelaySeconds { get; init; } = 3_600;

    [Range(0, 100)]
    public int RetryJitterPercent { get; init; } = 20;

    [Range(1, 3_600)]
    public int LeaseSeconds { get; init; } = 120;

    [Range(1, 600)]
    public int SmtpTimeoutSeconds { get; init; } = 30;

    [Range(10, 3_600)]
    public int BacklogProbeIntervalSeconds { get; init; } = 60;

    [Range(60, 86_400)]
    public int PendingAgeWarningSeconds { get; init; } = 300;

    [Range(1, 168)]
    public int CleanupIntervalHours { get; init; } = 24;

    [Range(1, 3_650)]
    public int SentRetentionDays { get; init; } = 30;

    [Range(1, 3_650)]
    public int SkippedRetentionDays { get; init; } = 30;

    [Range(1, 3_650)]
    public int FailedRetentionDays { get; init; } = 90;

    [Range(1, 10_000)]
    public int CleanupBatchSize { get; init; } = 500;
}
