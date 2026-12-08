using MediatR;
using Messaging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.Commands.DeleteNotification;
using Notifications.Application.Commands.MarkAllAsRead;
using Notifications.Application.Commands.MarkAsRead;
using Notifications.Application.Dtos;
using Notifications.Application.Queries.GetCategories;
using Notifications.Application.Queries.GetCounts;
using Notifications.Application.Queries.GetMyNotifications;
using Notifications.Application.Queries.GetUnreadCount;
using Setup.Domain.Pagination;
using Setup.Domain.ValueObjects;

namespace Notifications.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Tags("Notifications - Bell")]
public class NotificationsController(ISender sender) : ControllerBase
{
    [HttpGet("me")]
    public Task<PagedResponse<NotificationResponse>> GetMy(
        [FromQuery] GetMyNotificationsQuery query,
        CancellationToken ct = default
    ) => sender.Send(query, ct);

    [HttpGet("categories")]
    public Task<IReadOnlyCollection<NotificationCategory>> GetCategories(
        CancellationToken ct = default
    ) => sender.Send(new GetNotificationCategoriesQuery(), ct);

    [HttpGet("counts")]
    public Task<NotificationCountsResponse> GetCounts(CancellationToken ct = default) =>
        sender.Send(new GetNotificationCountsQuery(), ct);

    [HttpGet("unread-count")]
    public Task<UnreadCountResponse> GetUnreadCount(CancellationToken ct = default) =>
        sender.Send(new GetUnreadCountQuery(), ct);

    [HttpPatch("mark-as-read")]
    public Task MarkAsRead([FromBody] MarkAsReadDto dto, CancellationToken ct = default) =>
        sender.Send(new MarkAsReadCommand(dto.NotificationIds), ct);

    [HttpPatch("mark-all-as-read")]
    public Task MarkAllAsRead(CancellationToken ct = default) =>
        sender.Send(new MarkAllAsReadCommand(), ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteNotificationCommand(id), ct);
        return Ok();
    }
}
