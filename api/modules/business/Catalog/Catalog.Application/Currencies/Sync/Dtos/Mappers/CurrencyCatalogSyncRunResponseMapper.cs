using Catalog.Application.Currencies.Sync.Dtos.Responses;
using Catalog.Domain.Entities;

namespace Catalog.Application.Currencies.Sync.Dtos.Mappers;

public static class CurrencyCatalogSyncRunResponseMapper
{
    public static CurrencyCatalogSyncRunResponse ToResponse(this CurrencyCatalogSyncRun entity) =>
        new(
            entity.Id,
            entity.Trigger.ToString(),
            entity.Mode.ToString(),
            entity.Status.ToString(),
            entity.SourceUrl,
            entity.StartedAt,
            entity.FinishedAt,
            entity.RequestedByUserId,
            entity.Fingerprint,
            entity.CreatedCount,
            entity.UpdatedCount,
            entity.MarkedWithdrawnCount,
            entity.UnchangedCount,
            entity.NeedsReviewCount,
            entity.InvalidCount,
            entity.ErrorSummary
        );
}
