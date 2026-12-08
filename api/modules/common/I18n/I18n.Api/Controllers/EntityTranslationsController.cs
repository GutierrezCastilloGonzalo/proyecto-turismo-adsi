using Auth.Api.Authorization;
using I18n.Application;
using I18n.Application.EntityTranslations;
using I18n.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace I18n.Api.Controllers;

[ApiController]
[Route("api/entity-translations")]
[Tags("I18n - Traducciones")]
public sealed class EntityTranslationsController(ISender sender) : ControllerBase
{
    /// <summary>Registry de entidades y campos traducibles, para construir el formulario del admin.</summary>
    /// <remarks>
    /// Anónimo a propósito: devuelve la forma del registry, no datos. Lo consume
    /// scripts/generate-translatable.mjs del admin en tiempo de build, sin token,
    /// igual que /api/permissions. El CRUD de traducciones sigue permisado.
    /// </remarks>
    [HttpGet("translatable")]
    [AllowAnonymous]
    [ProducesResponseType(
        typeof(IReadOnlyList<TranslatableEntityResponse>),
        StatusCodes.Status200OK
    )]
    public Task<IReadOnlyList<TranslatableEntityResponse>> GetTranslatable(CancellationToken ct) =>
        sender.Send(new GetTranslatableEntitiesQuery(), ct);

    [HttpGet]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(PagedResponse<EntityTranslationResponse>),
        StatusCodes.Status200OK
    )]
    public Task<PagedResponse<EntityTranslationResponse>> GetAll(
        [FromQuery] GetAllEntityTranslationsQuery query,
        CancellationToken ct
    ) => sender.Send(query, ct);

    /// <summary>Lectura masiva: todas las traducciones de un conjunto de entidades en una llamada.</summary>
    [HttpGet("by-entities")]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<EntityTranslationResponse>),
        StatusCodes.Status200OK
    )]
    public Task<IReadOnlyList<EntityTranslationResponse>> GetByEntityIds(
        [FromQuery] GetEntityTranslationsByEntityIdsQuery query,
        CancellationToken ct
    ) => sender.Send(query, ct);

    [HttpGet("{id:guid}")]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(EntityTranslationDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<EntityTranslationDetailResponse> GetById(Guid id, CancellationToken ct) =>
        sender.Send(new GetEntityTranslationByIdQuery(id), ct);

    [HttpPost]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.Create)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<Guid>> Create(
        CreateEntityTranslationDto request,
        CancellationToken ct
    )
    {
        var id = await sender.Send(request.ToCommand(), ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPut("{id:guid}")]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.Update)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateEntityTranslationDto request,
        CancellationToken ct
    )
    {
        await sender.Send(request.ToCommand(id), ct);
        return Ok();
    }

    [HttpPatch("{id:guid}/toggle")]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Toggle(Guid id, ToggleDto request, CancellationToken ct)
    {
        await sender.Send(new ToggleEntityTranslationCommand(id, request.IsActive), ct);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [AuthorizePermission("EntityTranslation", EntityTranslationResource.Actions.Delete)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteEntityTranslationCommand(id), ct);
        return Ok();
    }
}
