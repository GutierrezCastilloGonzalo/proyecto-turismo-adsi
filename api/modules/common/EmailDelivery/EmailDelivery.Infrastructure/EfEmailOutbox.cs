using EmailDelivery.Application;
using EmailDelivery.Domain.Entities;
using Microsoft.Extensions.Options;
using Setup.Application.Common;

namespace EmailDelivery.Infrastructure;

internal sealed class EfEmailOutbox(IUnitOfWork uow, IOptions<EmailDeliveryOptions> options)
    : IEmailOutbox
{
    public void Enqueue(EmailDeliveryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        uow.Add(
            EmailOutboxMessage.CreatePending(
                request.DeduplicationKey,
                request.Recipient,
                request.Subject,
                request.HtmlBody,
                request.PlainTextBody,
                options.Value.MaxAttempts,
                ToDomainContext(request.Context)
            )
        );
    }

    public void EnqueueSkipped(
        string deduplicationKey,
        string reason,
        EmailDeliveryContext context
    ) =>
        uow.Add(
            EmailOutboxMessage.CreateSkipped(deduplicationKey, reason, ToDomainContext(context))
        );

    private static EmailDeliveryMessageContext ToDomainContext(EmailDeliveryContext context) =>
        new(
            context.BranchId,
            context.MessageTypeCode,
            context.MessageTypeLabel,
            context.RelatedEntityType,
            context.RelatedEntityId
        );
}
