namespace Sales.Application.ReversalReasons.Dtos;

public sealed record ReversalReasonResponse(
    Guid Id,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed record CreateReversalReasonRequest(string Name);

public sealed record UpdateReversalReasonRequest(string Name);

public sealed record ToggleReversalReasonRequest(bool IsActive);

public sealed record BookingStatusTransitionResponse(
    Guid Id,
    Guid BookingId,
    string FromStatus,
    string ToStatus,
    Guid? ReasonId,
    string? ReasonName,
    string? Detail,
    Guid CreatedByAccountId,
    string? SnapshotJson,
    DateTimeOffset CreatedAt
);
