using Microsoft.Extensions.Options;

namespace EmailDelivery.Infrastructure;

internal sealed class EmailDeliveryOptionsValidator : IValidateOptions<EmailDeliveryOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailDeliveryOptions options)
    {
        var failures = new List<string>();
        if (options.LeaseSeconds < options.SmtpTimeoutSeconds * 2)
            failures.Add("LeaseSeconds debe ser al menos el doble de SmtpTimeoutSeconds.");
        if (options.BatchSize < options.MaxParallelSends)
            failures.Add("BatchSize debe ser mayor o igual que MaxParallelSends.");
        if (options.MaxRetryDelaySeconds < options.BaseRetryDelaySeconds)
            failures.Add("MaxRetryDelaySeconds debe ser mayor o igual que BaseRetryDelaySeconds.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
