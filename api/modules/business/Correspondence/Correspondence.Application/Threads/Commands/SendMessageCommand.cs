using System.Text.Json;
using Correspondence.Application.Threads.Dtos;
using Correspondence.Domain.Entities;
using Correspondence.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.Outbox;

namespace Correspondence.Application.Threads.Commands;

/// <summary>
/// Encola un correo saliente. <paramref name="ThreadId"/> nulo abre una conversación nueva
/// (requiere <paramref name="ToAddress"/>); si se pasa, responde dentro del hilo existente.
/// </summary>
public sealed record SendMessageCommand(
    Guid AccountId,
    Guid? ThreadId,
    string? ToAddress,
    string Subject,
    string BodyText
) : IRequest<ThreadMessageResponse>;

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(300);
        RuleFor(x => x.BodyText).NotEmpty().MaximumLength(20_000);
        RuleFor(x => x.ToAddress)
            .NotEmpty()
            .EmailAddress()
            .When(x => x.ThreadId is null)
            .WithMessage("El destinatario es obligatorio para iniciar una conversación.");
    }
}

public sealed class SendMessageCommandHandler(
    IUnitOfWork uow,
    IValidator<SendMessageCommand> validator,
    IMailboxAccountRepository mailboxes,
    IEmailThreadRepository threads,
    IEmailMessageRepository messages,
    ICustomerDirectory customerDirectory
) : CommandHandler<SendMessageCommand, ThreadMessageResponse>(uow, validator)
{
    protected override async Task<ThreadMessageResponse> Execute(
        SendMessageCommand request,
        CancellationToken ct
    )
    {
        var mailbox =
            await mailboxes.GetByAccountIdAsync(request.AccountId, ct)
            ?? throw new DomainException(
                "Conecta tu buzón de correo antes de enviar mensajes.",
                title: "Buzón no configurado"
            );
        if (mailbox.Status != Domain.Enums.MailboxStatus.Active)
            throw new DomainException(
                "Tu buzón de correo necesita reconectarse antes de enviar mensajes.",
                title: "Buzón inválido"
            );

        EmailThread thread;
        EmailMessage? lastMessage = null;
        if (request.ThreadId is { } threadId)
        {
            thread =
                await threads.GetByIdAsync(threadId, ct) is { } found
                && found.MailboxAccountId == mailbox.Id
                    ? found
                    : throw NotFoundException.For<EmailThread>(threadId);
            lastMessage = await messages.GetLastInThreadAsync(thread.Id, ct);
        }
        else
        {
            // "Nueva conversación" siempre abre un hilo nuevo — igual que componer un correo
            // nuevo en cualquier cliente de correo real. El threading real (por Message-ID/
            // References) es lo que agrupa las respuestas, no el destinatario.
            var participant = request.ToAddress!.Trim().ToLowerInvariant();
            var customerId = await customerDirectory.FindCustomerIdByEmailAsync(participant, ct);
            thread = EmailThread.Start(mailbox.Id, participant, request.Subject, customerId);
            threads.Add(thread);
        }

        var (inReplyTo, references) = EmailMessage.BuildReplyHeaders(lastMessage);
        var toAddress = request.ThreadId is null ? request.ToAddress! : thread.ParticipantEmail;
        var message = EmailMessage.CreateOutbound(
            thread.Id,
            mailbox.Id,
            mailbox.EmailAddress,
            toAddress,
            request.Subject,
            request.BodyText,
            bodyHtml: null,
            inReplyTo,
            references
        );
        messages.Add(message);
        thread.RegisterOutbound(DateTimeOffset.UtcNow);

        // Entrega asíncrona vía el outbox genérico (setup.outbox_messages), igual que el resto
        // del sistema: SendCorrespondenceEmailOutboxHandler resuelve el conector de este buzón.
        Uow.Add(
            OutboxMessage.Create(
                type: "Correspondence.EmailQueued",
                payloadJson: JsonSerializer.Serialize(
                    new CorrespondenceEmailQueuedEvent(message.Id)
                ),
                deduplicationKey: $"correspondence.send:{message.Id}"
            )
        );

        return new ThreadMessageResponse(
            message.Id,
            message.ThreadId,
            message.Direction.ToString(),
            message.FromAddress,
            message.ToAddress,
            message.Subject,
            message.BodyText,
            message.BodyHtml,
            message.SentAt,
            message.Status.ToString(),
            // Enviar adjuntos todavía no existe (ver roadmap en docs/correspondence.md) — un
            // mensaje recién saliente nunca los tiene.
            []
        );
    }
}

public sealed record CorrespondenceEmailQueuedEvent(Guid MessageId);
