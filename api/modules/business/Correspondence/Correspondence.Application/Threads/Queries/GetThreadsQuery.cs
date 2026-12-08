using Correspondence.Application.Threads.Dtos;
using Correspondence.Domain.Entities;
using Correspondence.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;
using Setup.Domain.Pagination;

namespace Correspondence.Application.Threads.Queries;

public sealed record GetThreadsQuery(
    Guid AccountId,
    EmailCategory? Category = null,
    int Page = 1,
    int PageSize = 20
) : IRequest<PagedResponse<ThreadListItemResponse>>;

public sealed class GetThreadsQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetThreadsQuery, PagedResponse<ThreadListItemResponse>>
{
    /// <summary>Largo del recorte del último mensaje mostrado en el listado, estilo chat.</summary>
    private const int PreviewMaxLength = 80;

    public async Task<PagedResponse<ThreadListItemResponse>> Handle(
        GetThreadsQuery request,
        CancellationToken ct
    )
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 20 : request.PageSize;

        var mailbox = await uow.Query<MailboxAccount>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.AccountId == request.AccountId)
            .Select(x => new { x.Id })
            .SingleOrDefaultAsync(ct);
        if (mailbox is null)
            return new PagedResponse<ThreadListItemResponse>([], 0, page, pageSize);

        var threadsQuery = uow.Query<EmailThread>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.MailboxAccountId == mailbox.Id);

        if (request.Category is { } category)
            threadsQuery = threadsQuery.Where(x => x.Category == category);

        var total = await threadsQuery.CountAsync(ct);

        // Subquery correlacionada por hilo: el último mensaje (cualquier dirección) es lo que
        // se muestra como preview, igual que en un chat — no hace falta traer todos los
        // mensajes del hilo para esto, EF lo traduce a un CROSS APPLY/subquery por fila.
        var items = await threadsQuery
            .OrderByDescending(x => x.LastMessageAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.ParticipantEmail,
                x.Subject,
                x.LastMessageAt,
                x.UnreadCount,
                x.IsArchived,
                x.CustomerId,
                x.Category,
                LastMessage = uow.Query<EmailMessage>()
                    .Where(m => m.IsActive && m.ThreadId == x.Id)
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new { m.BodyText, m.Direction })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var responses = items
            .Select(x => new ThreadListItemResponse(
                x.Id,
                x.ParticipantEmail,
                x.Subject,
                x.LastMessageAt,
                x.UnreadCount,
                x.IsArchived,
                x.CustomerId,
                Truncate(x.LastMessage?.BodyText),
                x.LastMessage?.Direction.ToString(),
                x.Category.ToString()
            ))
            .ToList();

        return new PagedResponse<ThreadListItemResponse>(responses, total, page, pageSize);
    }

    private static string? Truncate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var singleLine = text.ReplaceLineEndings(" ").Trim();
        return singleLine.Length <= PreviewMaxLength
            ? singleLine
            : singleLine[..PreviewMaxLength].TrimEnd() + "…";
    }
}
