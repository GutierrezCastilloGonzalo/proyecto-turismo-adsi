using MediatR;
using Notifications.Application.Dtos;

namespace Notifications.Application.Queries.GetUnreadCount;

public sealed record GetUnreadCountQuery : IRequest<UnreadCountResponse>;
