using FluentValidation;

namespace Notifications.Application.Commands.MarkAsRead;

public sealed class MarkAsReadValidator : AbstractValidator<MarkAsReadCommand>
{
    public MarkAsReadValidator()
    {
        RuleFor(x => x.NotificationIds).NotEmpty();
    }
}
