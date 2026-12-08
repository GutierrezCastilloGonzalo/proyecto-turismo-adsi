using MediatR;

namespace Notifications.Application.Commands.SubscribePush;

public sealed record SubscribePushCommand(string Endpoint, string P256dh, string Auth) : IRequest;
