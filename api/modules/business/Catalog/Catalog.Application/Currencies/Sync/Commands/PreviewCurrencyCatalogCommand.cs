using Catalog.Application.Currencies.Sync.Dtos.Responses;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;
using Setup.Domain.Sync;

namespace Catalog.Application.Currencies.Sync.Commands;

public sealed record PreviewCurrencyCatalogCommand : IRequest<CurrencyCatalogSyncPreviewResponse>;

public sealed class PreviewCurrencyCatalogCommandValidator
    : AbstractValidator<PreviewCurrencyCatalogCommand>;

public sealed class PreviewCurrencyCatalogCommandHandler(
    IUnitOfWork uow,
    IValidator<PreviewCurrencyCatalogCommand> validator,
    ICurrencyRepository currencies,
    ICurrencyCatalogSyncRunRepository runs,
    ICurrencyCatalogSource source,
    IDistributedSyncLock syncLock,
    ICurrentUserContext currentUser
)
    : CommandHandler<PreviewCurrencyCatalogCommand, CurrencyCatalogSyncPreviewResponse>(
        uow,
        validator
    )
{
    private const string LockName = "currency-catalog-sync";

    protected override async Task<CurrencyCatalogSyncPreviewResponse> Execute(
        PreviewCurrencyCatalogCommand request,
        CancellationToken ct
    )
    {
        if (!await syncLock.TryAcquireAsync(LockName, ct))
            throw new ConflictException(
                "Ya hay una sincronización de monedas en curso, esperá a que termine."
            );

        var run = CurrencyCatalogSyncRun.Start(
            SyncRunTrigger.Manual,
            SyncRunMode.Preview,
            "pending",
            currentUser.AccountId
        );
        runs.Add(run);

        try
        {
            var fetch = await source.FetchAsync(ct);
            run.SetSourceUrl(fetch.SourceUrl);
            var diff = await CurrencyCatalogDiffCalculator.ComputeAsync(
                fetch.Entries,
                currencies,
                ct
            );

            run.CompleteAsPreview(
                diff.Fingerprint,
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
                diff.Fingerprint,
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
