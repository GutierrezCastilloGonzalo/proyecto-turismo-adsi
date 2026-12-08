using EmailDelivery.Application.EmailDeliveries.Dtos;
using EmailDelivery.Domain.Entities;
using EmailDelivery.Domain.Enums;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;
using Setup.Domain.ValueObjects;

namespace EmailDelivery.Application.EmailDeliveries.Commands;

public sealed record ScheduleManualEmailRetryCommand(Guid Id)
    : IRequest<EmailDeliveryDetailResponse>;

public sealed class ScheduleManualEmailRetryCommandValidator
    : AbstractValidator<ScheduleManualEmailRetryCommand>
{
    public ScheduleManualEmailRetryCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class ScheduleManualEmailRetryCommandHandler(
    IUnitOfWork uow,
    IValidator<ScheduleManualEmailRetryCommand> validator,
    IEmailDeliveryRepository deliveries,
    ICurrentUserContext context
) : CommandHandler<ScheduleManualEmailRetryCommand, EmailDeliveryDetailResponse>(uow, validator)
{
    protected override async Task<EmailDeliveryDetailResponse> Execute(
        ScheduleManualEmailRetryCommand request,
        CancellationToken ct
    )
    {
        var message = await deliveries.FindForManualRetryAsync(request.Id, null, true, ct);
        if (message is null)
            throw NotFoundException.For<EmailOutboxMessage>(request.Id);
        if (
            message.Status != EmailDeliveryStatus.Failed
            || string.IsNullOrWhiteSpace(message.Recipient)
        )
            throw new ConflictException(
                "El correo ya no está disponible para reintento manual.",
                "Reintento no disponible"
            );

        var actor =
            ActorSnapshot.From(context)
            ?? throw new ConflictException(
                "No se pudo identificar al usuario que solicita el reintento."
            );
        message.ScheduleManualRetry(DateTimeOffset.UtcNow, actor);
        return EmailDeliveryPresentation.ToDetail(message);
    }
}
