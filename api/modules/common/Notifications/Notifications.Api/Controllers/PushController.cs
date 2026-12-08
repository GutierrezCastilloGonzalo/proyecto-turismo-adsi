using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Notifications.Application.Commands.SubscribePush;
using Notifications.Infrastructure.Options;

namespace Notifications.Api.Controllers;

[ApiController]
[Route("api/push")]
[Tags("Notifications - Push")]
public class PushController(ISender sender, IOptions<WebPushOptions> options) : ControllerBase
{
    /// <summary>Returns the VAPID public key for the frontend to subscribe.</summary>
    [HttpGet("vapid-key")]
    public IActionResult GetVapidKey() => Ok(new { publicKey = options.Value.PublicKey });

    /// <summary>Stores a push subscription for the current user.</summary>
    [HttpPost("subscribe")]
    public Task Subscribe(
        [FromBody] SubscribePushCommand command,
        CancellationToken ct = default
    ) => sender.Send(command, ct);
}
