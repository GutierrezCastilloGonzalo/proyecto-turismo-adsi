using System.Linq.Expressions;
using EmailDelivery.Application.EmailDeliveries.Dtos;
using EmailDelivery.Domain.Entities;
using EmailDelivery.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;
using Setup.Application.Pagination;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;
using Setup.Domain.Pagination;

namespace EmailDelivery.Application.EmailDeliveries.Queries;

public sealed class GetEmailDeliveriesQuery
    : PagedRequest,
        IRequest<PagedResponse<EmailDeliveryListItemResponse>>
{
    public List<EmailDeliveryStatus>? Statuses { get; set; }
    public List<string>? MessageTypeCodes { get; set; }
    public bool? AttentionOnly { get; set; }
}

public sealed class GetEmailDeliveriesQueryValidator : AbstractValidator<GetEmailDeliveriesQuery>
{
    public GetEmailDeliveriesQueryValidator()
    {
        RuleForEach(x => x.Statuses).IsInEnum();
        RuleForEach(x => x.MessageTypeCodes).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Search)
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().Length >= 3)
            .WithMessage("La búsqueda debe tener al menos 3 caracteres.");
        RuleForEach(x => x.SortBy)
            .Must(value =>
                new[]
                {
                    "createdAt",
                    "status",
                    "lastAttemptAt",
                    "nextAttemptAt",
                    "sentAt",
                    "attemptCount",
                }.Contains(value, StringComparer.OrdinalIgnoreCase)
            )
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetEmailDeliveriesQueryHandler(
    IUnitOfWork uow,
    ICurrentUserContext context,
    IValidator<GetEmailDeliveriesQuery> validator
) : IRequestHandler<GetEmailDeliveriesQuery, PagedResponse<EmailDeliveryListItemResponse>>
{
    private static readonly Dictionary<
        string,
        System.Linq.Expressions.Expression<Func<EmailOutboxMessage, object?>>
    > SortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["createdAt"] = x => x.CreatedAt,
        ["status"] = x => x.Status,
        ["lastAttemptAt"] = x => x.LastAttemptAt,
        ["nextAttemptAt"] = x => x.NextAttemptAt,
        ["sentAt"] = x => x.SentAt,
        ["attemptCount"] = x => x.AttemptCount,
    };

    public async Task<PagedResponse<EmailDeliveryListItemResponse>> Handle(
        GetEmailDeliveriesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var query = Scope(uow.Query<EmailOutboxMessage>(), context).AsNoTracking();
        query = query.Where(x => x.IsActive);

        if (request.Statuses is { Count: > 0 })
            query = query.Where(x => request.Statuses.Contains(x.Status));
        if (request.MessageTypeCodes is { Count: > 0 })
            query = query.Where(x =>
                x.MessageTypeCode != null && request.MessageTypeCodes.Contains(x.MessageTypeCode)
            );
        if (request.AttentionOnly == true)
            query = query.Where(x => x.Status == EmailDeliveryStatus.Failed);
        if (request.DateFrom.HasValue)
            query = query.Where(x => x.CreatedAt >= request.DateFrom.Value);
        if (request.DateTo.HasValue)
            query = query.Where(x => x.CreatedAt <= request.DateTo.Value);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            if (Guid.TryParse(term, out var identifier))
                query = query.Where(x => x.Id == identifier || x.RelatedEntityId == identifier);
            else
                query = query.Where(x => x.DeduplicationKey.ToLower().Contains(term));
        }

        query = query.ApplySorting(
            request.GetSortCriteria(),
            SortFields,
            "createdAt",
            SortDirection.Desc
        );
        return await query.ToPagedResponseAsync(request, EmailDeliveryPresentation.ToListItem, ct);
    }

    internal static IQueryable<EmailOutboxMessage> Scope(
        IQueryable<EmailOutboxMessage> query,
        ICurrentUserContext context
    )
    {
        return query;
    }
}

public sealed record GetEmailDeliveryQuery(Guid Id, bool IncludePreview = false)
    : IRequest<EmailDeliveryDetailResponse>;

public sealed class GetEmailDeliveryQueryHandler(IUnitOfWork uow, ICurrentUserContext context)
    : IRequestHandler<GetEmailDeliveryQuery, EmailDeliveryDetailResponse>
{
    public async Task<EmailDeliveryDetailResponse> Handle(
        GetEmailDeliveryQuery request,
        CancellationToken ct
    )
    {
        var query = GetEmailDeliveriesQueryHandler
            .Scope(uow.Query<EmailOutboxMessage>(), context)
            .AsNoTracking()
            .Where(x => x.IsActive && x.Id == request.Id);
        var message = request.IncludePreview
            ? await query.Select(ToDetailWithPreview).SingleOrDefaultAsync(ct)
            : await query.Select(ToDetailWithoutPreview).SingleOrDefaultAsync(ct);

        return message is null
            ? throw NotFoundException.For<EmailOutboxMessage>(request.Id)
            : EmailDeliveryPresentation.ToDetail(message);
    }

    private static readonly Expression<
        Func<EmailOutboxMessage, EmailDeliveryDetailData>
    > ToDetailWithoutPreview = message => new EmailDeliveryDetailData(
        message.Id,
        message.BranchId ?? Guid.Empty,
        message.MessageTypeCode!,
        message.MessageTypeLabel!,
        message.RelatedEntityType!,
        message.RelatedEntityId ?? Guid.Empty,
        message.Recipient,
        message.Status,
        message.AttemptCount,
        message.MaxAttempts,
        message.ManualRetryCount,
        message.CreatedAt,
        message.LastAttemptAt,
        message.NextAttemptAt,
        message.SentAt,
        message.LastErrorCode,
        message.LastError,
        message.SkipReason,
        message.LastManualRetryAt,
        message.LastManualRetryActor,
        null
    );

    private static readonly Expression<
        Func<EmailOutboxMessage, EmailDeliveryDetailData>
    > ToDetailWithPreview = message => new EmailDeliveryDetailData(
        message.Id,
        message.BranchId ?? Guid.Empty,
        message.MessageTypeCode!,
        message.MessageTypeLabel!,
        message.RelatedEntityType!,
        message.RelatedEntityId ?? Guid.Empty,
        message.Recipient,
        message.Status,
        message.AttemptCount,
        message.MaxAttempts,
        message.ManualRetryCount,
        message.CreatedAt,
        message.LastAttemptAt,
        message.NextAttemptAt,
        message.SentAt,
        message.LastErrorCode,
        message.LastError,
        message.SkipReason,
        message.LastManualRetryAt,
        message.LastManualRetryActor,
        message.HtmlBody
    );
}

public sealed record GetEmailDeliveryOverviewQuery : IRequest<EmailDeliveryOverviewResponse>;

public sealed class GetEmailDeliveryOverviewQueryHandler(
    IUnitOfWork uow,
    ICurrentUserContext context
) : IRequestHandler<GetEmailDeliveryOverviewQuery, EmailDeliveryOverviewResponse>
{
    public async Task<EmailDeliveryOverviewResponse> Handle(
        GetEmailDeliveryOverviewQuery request,
        CancellationToken ct
    )
    {
        var query = GetEmailDeliveriesQueryHandler
            .Scope(uow.Query<EmailOutboxMessage>(), context)
            .Where(x => x.IsActive)
            .AsNoTracking();
        var metrics = await query
            .GroupBy(_ => 1)
            .Select(group => new
            {
                RequiresAttention = group.Count(x => x.Status == EmailDeliveryStatus.Failed),
                InProgress = group.Count(x =>
                    x.Status == EmailDeliveryStatus.Pending
                    || x.Status == EmailDeliveryStatus.Sending
                    || x.Status == EmailDeliveryStatus.RetryScheduled
                ),
                OldestPendingAt = group
                    .Where(x =>
                        x.Status == EmailDeliveryStatus.Pending
                        || x.Status == EmailDeliveryStatus.RetryScheduled
                    )
                    .Select(x => (DateTimeOffset?)x.CreatedAt)
                    .Min(),
                LastSentAt = group
                    .Where(x => x.Status == EmailDeliveryStatus.Sent)
                    .Max(x => x.SentAt),
            })
            .SingleOrDefaultAsync(ct);
        var requiresAttention = metrics?.RequiresAttention ?? 0;
        var inProgress = metrics?.InProgress ?? 0;
        var oldestPendingAt = metrics?.OldestPendingAt;
        var lastSentAt = metrics?.LastSentAt;
        var state =
            requiresAttention > 0
                ? new EmailDeliveryOperationalStateInfo(
                    EmailDeliveryOperationalState.AttentionRequired,
                    "ATTENTION_REQUIRED",
                    "Requiere atención"
                )
            : inProgress > 0
                ? new EmailDeliveryOperationalStateInfo(
                    EmailDeliveryOperationalState.Operational,
                    "OPERATIONAL",
                    "Operativo"
                )
            : new EmailDeliveryOperationalStateInfo(
                EmailDeliveryOperationalState.NoRecentActivity,
                "NO_RECENT_ACTIVITY",
                "Sin actividad reciente"
            );
        return new EmailDeliveryOverviewResponse(
            requiresAttention,
            inProgress,
            oldestPendingAt,
            lastSentAt,
            state
        );
    }
}

public sealed record GetEmailDeliveryInboxSummaryQuery
    : IRequest<EmailDeliveryInboxSummaryResponse>;

public sealed class GetEmailDeliveryInboxSummaryQueryHandler(
    IUnitOfWork uow,
    ICurrentUserContext context
) : IRequestHandler<GetEmailDeliveryInboxSummaryQuery, EmailDeliveryInboxSummaryResponse>
{
    public async Task<EmailDeliveryInboxSummaryResponse> Handle(
        GetEmailDeliveryInboxSummaryQuery request,
        CancellationToken ct
    )
    {
        var query = GetEmailDeliveriesQueryHandler
            .Scope(uow.Query<EmailOutboxMessage>(), context)
            .Where(x => x.IsActive)
            .AsNoTracking();

        var counts = await query
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                RequiresAttention = group.Count(x => x.Status == EmailDeliveryStatus.Failed),
                InProgress = group.Count(x =>
                    x.Status == EmailDeliveryStatus.Pending
                    || x.Status == EmailDeliveryStatus.Sending
                    || x.Status == EmailDeliveryStatus.RetryScheduled
                ),
                Completed = group.Count(x =>
                    x.Status == EmailDeliveryStatus.Sent || x.Status == EmailDeliveryStatus.Skipped
                ),
            })
            .SingleOrDefaultAsync(ct);

        var messageTypes = await query
            .Where(x => x.MessageTypeCode != null && x.MessageTypeLabel != null)
            .GroupBy(x => new { x.MessageTypeCode, x.MessageTypeLabel })
            .OrderBy(group => group.Key.MessageTypeLabel)
            .ThenBy(group => group.Key.MessageTypeCode)
            .Select(group => new EmailDeliveryMessageTypeSummaryResponse(
                group.Key.MessageTypeCode!,
                group.Key.MessageTypeLabel!,
                group.Count()
            ))
            .ToListAsync(ct);

        return new EmailDeliveryInboxSummaryResponse(
            counts?.Total ?? 0,
            counts?.RequiresAttention ?? 0,
            counts?.InProgress ?? 0,
            counts?.Completed ?? 0,
            messageTypes
        );
    }
}
