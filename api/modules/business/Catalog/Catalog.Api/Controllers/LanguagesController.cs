using Auth.Api.Authorization;
using Catalog.Application.Languages.Commands;
using Catalog.Application.Languages.Dtos;
using Catalog.Application.Languages.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/languages")]
[Tags("Languages")]
[Authorize]
public sealed class LanguagesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Language", LanguageResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<LanguageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<LanguageResponse>>> List(
        [FromQuery] GetLanguagesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{languageId:guid}")]
    [AuthorizePermission("Language", LanguageResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(LanguageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LanguageResponse>> Get(Guid languageId, CancellationToken ct) =>
        Ok(await sender.Send(new GetLanguageByIdQuery(languageId), ct));

    [HttpPost]
    [AuthorizePermission("Language", LanguageResource.Actions.Create)]
    [ProducesResponseType(typeof(LanguageResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<LanguageResponse>> Create(
        [FromBody] CreateLanguageRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(new CreateLanguageCommand(request.Code, request.Name), ct);
        return Created($"/api/languages/{response.Id}", response);
    }

    [HttpPut("{languageId:guid}")]
    [AuthorizePermission("Language", LanguageResource.Actions.Update)]
    [ProducesResponseType(typeof(LanguageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LanguageResponse>> Update(
        Guid languageId,
        [FromBody] UpdateLanguageRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateLanguageCommand(languageId, request.Name), ct));

    [HttpPut("{languageId:guid}/set-default")]
    [AuthorizePermission("Language", LanguageResource.Actions.SetDefault)]
    [ProducesResponseType(typeof(LanguageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LanguageResponse>> SetDefault(
        Guid languageId,
        CancellationToken ct
    ) => Ok(await sender.Send(new SetDefaultLanguageCommand(languageId), ct));

    [HttpDelete("{languageId:guid}")]
    [AuthorizePermission("Language", LanguageResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid languageId, CancellationToken ct)
    {
        await sender.Send(new DeleteLanguageCommand(languageId), ct);
        return Ok(new MessageResponse("Idioma eliminado."));
    }

    [HttpPut("{languageId:guid}/deactivate")]
    [AuthorizePermission("Language", LanguageResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid languageId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateLanguageCommand(languageId), ct);
        return Ok(new MessageResponse("Idioma desactivado."));
    }

    [HttpPut("{languageId:guid}/activate")]
    [AuthorizePermission("Language", LanguageResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid languageId, CancellationToken ct)
    {
        await sender.Send(new ActivateLanguageCommand(languageId), ct);
        return Ok(new MessageResponse("Idioma activado."));
    }
}
