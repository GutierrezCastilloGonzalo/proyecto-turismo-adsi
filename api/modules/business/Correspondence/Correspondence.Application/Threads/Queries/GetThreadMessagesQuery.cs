using Correspondence.Application.Threads.Dtos;
using Correspondence.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Correspondence.Application.Threads.Queries;

public sealed record GetThreadMessagesQuery(Guid AccountId, Guid ThreadId)
    : IRequest<List<ThreadMessageResponse>>;

public sealed class GetThreadMessagesQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetThreadMessagesQuery, List<ThreadMessageResponse>>
{
    public async Task<List<ThreadMessageResponse>> Handle(
        GetThreadMessagesQuery request,
        CancellationToken ct
    )
    {
        var thread = await uow.Query<EmailThread>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.Id == request.ThreadId)
            .Select(x => new { x.Id, x.MailboxAccountId })
            .SingleOrDefaultAsync(ct);
        if (thread is null)
            throw NotFoundException.For<EmailThread>(request.ThreadId);

        var ownsThread = await uow.Query<MailboxAccount>()
            .AsNoTracking()
            .AnyAsync(x => x.Id == thread.MailboxAccountId && x.AccountId == request.AccountId, ct);
        if (!ownsThread)
            throw NotFoundException.For<EmailThread>(request.ThreadId);

        return await uow.Query<EmailMessage>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.ThreadId == request.ThreadId)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new ThreadMessageResponse(
                x.Id,
                x.ThreadId,
                x.Direction.ToString(),
                x.FromAddress,
                x.ToAddress,
                x.Subject,
                x.BodyText,
                x.BodyHtml,
                x.SentAt,
                x.Status.ToString(),
                uow.Query<EmailAttachment>()
                    .Where(a => a.IsActive && a.MessageId == x.Id)
                    .OrderBy(a => a.CreatedAt)
                    .Select(a => new EmailAttachmentResponse(
                        a.Id,
                        a.FileName,
                        a.ContentType,
                        a.SizeBytes,
                        a.StorageUrl
                    ))
                    .ToList()
            ))
            .ToListAsync(ct);
    }
}
