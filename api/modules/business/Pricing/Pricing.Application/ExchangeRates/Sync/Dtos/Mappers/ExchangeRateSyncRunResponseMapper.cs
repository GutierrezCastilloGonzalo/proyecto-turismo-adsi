using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Domain.Entities;

namespace Pricing.Application.ExchangeRates.Sync.Dtos.Mappers;

public static class ExchangeRateSyncRunResponseMapper
{
    public static ExchangeRateSyncRunResponse ToResponse(this ExchangeRateSyncRun entity) =>
        new(
            entity.Id,
            entity.Trigger.ToString(),
            entity.Mode.ToString(),
            entity.Status.ToString(),
            entity.SourceName,
            entity.SourceUrl,
            entity.BaseCurrencyId,
            entity.TargetCurrencyId,
            entity.FromDate,
            entity.ToDate,
            entity.StartedAt,
            entity.FinishedAt,
            entity.RequestedByUserId,
            entity.Fingerprint,
            entity.CreatedCount,
            entity.UpdatedCount,
            entity.UnchangedCount,
            entity.ErrorSummary
        );
}
