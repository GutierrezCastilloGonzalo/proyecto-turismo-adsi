using Correspondence.Application.Mailbox.Dtos;
using Correspondence.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Correspondence.Application.Mailbox.Queries;

public sealed record GetMailboxQuery(Guid AccountId) : IRequest<MailboxResponse>;

public sealed class GetMailboxQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMailboxQuery, MailboxResponse>
{
    public async Task<MailboxResponse> Handle(GetMailboxQuery request, CancellationToken ct)
    {
        var mailbox = await uow.Query<MailboxAccount>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.AccountId == request.AccountId)
            .Select(x => new MailboxResponse(
                true,
                x.EmailAddress,
                x.Provider.ToString(),
                x.Status.ToString(),
                x.LastSyncedAt,
                x.LastError
            ))
            .SingleOrDefaultAsync(ct);

        return mailbox ?? Dtos.MailboxResponse.NotConfigured;
    }
}
