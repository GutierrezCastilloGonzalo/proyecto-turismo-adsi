using EmailDelivery.Application.EmailDeliveries;
using EmailDelivery.Application.EmailDeliveries.Dtos;
using EmailDelivery.Domain.Entities;
using EmailDelivery.Domain.Enums;
using EmailDelivery.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace EmailDelivery.Infrastructure;

internal sealed class RelatedEmailDeliveryPreviewReader(IUnitOfWork uow)
    : IRelatedEmailDeliveryPreviewReader
{
    public async Task<EmailDeliveryRelatedPreview?> FindLatestSentAsync(
        Guid branchId,
        string relatedEntityType,
        Guid relatedEntityId,
        CancellationToken ct
    )
    {
        ArgumentOutOfRangeException.ThrowIfEqual(branchId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(relatedEntityType);
        ArgumentOutOfRangeException.ThrowIfEqual(relatedEntityId, Guid.Empty);

        var message = await uow.Query<EmailOutboxMessage>()
            .AsNoTracking()
            .Where(x =>
                x.IsActive
                && x.BranchId == branchId
                && x.RelatedEntityType == relatedEntityType
                && x.RelatedEntityId == relatedEntityId
                && x.Status == EmailDeliveryStatus.Sent
                && x.SentAt != null
                && x.MessageTypeCode != null
                && x.MessageTypeLabel != null
            )
            .OrderByDescending(x => x.SentAt)
            .ThenByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.MessageTypeCode,
                x.MessageTypeLabel,
                x.Recipient,
                x.Subject,
                x.PlainTextBody,
                x.SentAt,
            })
            .FirstOrDefaultAsync(ct);

        return message is null
            ? null
            : new EmailDeliveryRelatedPreview(
                message.Id,
                message.MessageTypeCode!,
                message.MessageTypeLabel!,
                EmailDeliveryStatusResponse.From(
                    EmailDeliveryStatusInfo.From(EmailDeliveryStatus.Sent)
                ),
                EmailDeliveryPreviewSanitizer.MaskRecipient(message.Recipient),
                message.Subject,
                EmailDeliveryPreviewSanitizer.CreatePreviewText(message.PlainTextBody),
                message.SentAt!.Value
            );
    }
}
