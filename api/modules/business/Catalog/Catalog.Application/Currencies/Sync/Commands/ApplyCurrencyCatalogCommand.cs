using Catalog.Application.Currencies.Sync.Dtos.Responses;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;
using Setup.Domain.Sync;

namespace Catalog.Application.Currencies.Sync.Commands;

public sealed record ApplyCurrencyCatalogCommand(string ExpectedFingerprint)
    : IRequest<CurrencyCatalogSyncPreviewResponse>;

public sealed class ApplyCurrencyCatalogCommandValidator
    : AbstractValidator<ApplyCurrencyCatalogCommand>
{
    public ApplyCurrencyCatalogCommandValidator()
    {
        RuleFor(x => x.ExpectedFingerprint).NotEmpty();
    }
}

public sealed class ApplyCurrencyCatalogCommandHandler(
    IUnitOfWork uow,
    IValidator<ApplyCurrencyCatalogCommand> validator,
    ICurrencyRepository currencies,
    ICurrencyCatalogSyncRunRepository runs,
    ICurrencyCatalogSource source,
    IDistributedSyncLock syncLock,
    ICurrentUserContext currentUser,
    IEntityTranslationSync translationSync
) : CommandHandler<ApplyCurrencyCatalogCommand, CurrencyCatalogSyncPreviewResponse>(uow, validator)
{
    private const string LockName = "currency-catalog-sync";

    protected override async Task<CurrencyCatalogSyncPreviewResponse> Execute(
        ApplyCurrencyCatalogCommand request,
        CancellationToken ct
    )
    {
        if (!await syncLock.TryAcquireAsync(LockName, ct))
            throw new ConflictException(
                "Ya hay una sincronización de monedas en curso, esperá a que termine."
            );

        var run = CurrencyCatalogSyncRun.Start(
            SyncRunTrigger.Manual,
            SyncRunMode.Apply,
            "pending",
            currentUser.AccountId
        );
        runs.Add(run);

        try
        {
            var fetch = await source.FetchAsync(ct);
            run.SetSourceUrl(fetch.SourceUrl);

            var freshFingerprint = CurrencyCatalogDiffCalculator.ComputeFingerprint(fetch.Entries);
            if (
                !string.Equals(
                    freshFingerprint,
                    request.ExpectedFingerprint,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                throw new ConflictException(
                    "El catálogo ISO 4217 cambió desde el último preview, volvé a previsualizar."
                );
            }

            var diff = await CurrencyCatalogDiffCalculator.ComputeAsync(
                fetch.Entries,
                currencies,
                ct
            );

            var existing = await currencies.FindAllUnfilteredAsync(ct);
            var existingByCode = existing.ToDictionary(
                x => x.Code,
                StringComparer.OrdinalIgnoreCase
            );
            var fetchedByCode = fetch.Entries.ToDictionary(
                x => x.Code,
                StringComparer.OrdinalIgnoreCase
            );

            foreach (var entry in fetch.Entries)
            {
                if (existingByCode.TryGetValue(entry.Code, out var current))
                {
                    current.ApplyOfficialMetadata(
                        entry.OfficialName,
                        entry.NumericCode,
                        entry.MinorUnitDigits,
                        IsoCurrencyStatus.Current,
                        entry.Classification,
                        freshFingerprint
                    );
                    continue;
                }

                var created = Currency.CreateFromOfficial(
                    entry.Code,
                    entry.OfficialName,
                    entry.NumericCode,
                    entry.MinorUnitDigits,
                    IsoCurrencyStatus.Current,
                    entry.Classification,
                    freshFingerprint
                );
                currencies.Add(created);

                await translationSync.UpsertAdminLocaleAsync(
                    CatalogEntityTypes.Currency,
                    created.Id,
                    TranslationFieldValues.NameOnly(entry.OfficialName),
                    ct
                );
            }

            foreach (var current in existing)
            {
                if (
                    current.IsoStatus != IsoCurrencyStatus.Unknown
                    && current.IsoStatus != IsoCurrencyStatus.Withdrawn
                    && !fetchedByCode.ContainsKey(current.Code)
                )
                {
                    current.ApplyOfficialMetadata(
                        current.OfficialName,
                        current.NumericCode,
                        current.MinorUnitDigits,
                        IsoCurrencyStatus.Withdrawn,
                        current.Classification,
                        freshFingerprint
                    );
                    current.DisableForSales();
                    current.MarkForReview();
                }
            }

            run.CompleteAsApplied(
                freshFingerprint,
                diff.Created,
                diff.Updated,
                diff.MarkedWithdrawn,
                diff.Unchanged,
                diff.NeedsReview,
                invalid: 0
            );

            return new CurrencyCatalogSyncPreviewResponse(
                diff.Created,
                diff.Updated,
                diff.MarkedWithdrawn,
                diff.Unchanged,
                diff.NeedsReview,
                freshFingerprint,
                diff.SampleChangedCodes
            );
        }
        catch (Exception ex) when (ex is not ConflictException)
        {
            run.Fail(ex.Message);
            throw;
        }
    }
}
