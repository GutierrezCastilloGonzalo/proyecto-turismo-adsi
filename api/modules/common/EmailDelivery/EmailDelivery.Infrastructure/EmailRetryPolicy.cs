namespace EmailDelivery.Infrastructure;

internal static class EmailRetryPolicy
{
    public static DateTimeOffset NextAttemptAt(
        int failedAttempts,
        DateTimeOffset now,
        EmailDeliveryOptions options
    )
    {
        var exponent = Math.Max(0, failedAttempts - 1);
        var seconds = Math.Min(
            options.MaxRetryDelaySeconds,
            options.BaseRetryDelaySeconds * Math.Pow(2, exponent)
        );
        var jitter = seconds * options.RetryJitterPercent / 100d;
        var signedJitter = Random.Shared.NextDouble() * jitter * 2d - jitter;
        return now.AddSeconds(Math.Max(1, seconds + signedJitter));
    }
}
