using Auth.Api.Authorization;
using Catalog.Application.TourImages.Commands;
using Catalog.Application.TourImages.Dtos;
using Catalog.Application.TourImages.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Storage.Presentation;

namespace Catalog.Api.Controllers;

/// <summary>
/// La galería de un tour. Colección hija: el tourId viaja en la ruta y nunca en el body, y los
/// permisos son los de Tour — quien edita un tour edita sus fotos. Es la misma desviación consciente
/// de la letra del criterio «permiso Resource:Action» que ya tienen los itinerarios; un
/// TourImageResource propio arrastraría al admin.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/images")]
[Tags("Imágenes de tour")]
[Authorize]
public sealed class TourImagesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<TourImageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourImageResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourImagesByTourQuery(tourId), ct));

    [HttpGet("{imageId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TourImageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourImageResponse>> Get(
        Guid tourId,
        Guid imageId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourImageByIdQuery(tourId, imageId), ct));

    /// <summary>
    /// Multipart: el archivo llega como IFormFile y el alt como campo de texto del mismo formulario.
    /// El buffer se lee entero en memoria — el tope de 5 MB del [FileConfig] lo hace razonable.
    /// </summary>
    [HttpPost]
    [AuthorizePermission("Tour", TourResource.Actions.Create)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(TourImageResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourImageResponse>> Upload(
        Guid tourId,
        IFormFile file,
        [FromForm] string? altText,
        [FromForm] Guid? itineraryId,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new UploadTourImageCommand(
                tourId,
                await file.ToStorageDtoAsync(ct),
                altText,
                itineraryId
            ),
            ct
        );
        return Created($"/api/tours/{tourId}/images/{response.Id}", response);
    }

    [HttpPut("{imageId:guid}/itinerary")]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(TourImageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourImageResponse>> AssignItinerary(
        Guid tourId,
        Guid imageId,
        [FromBody] AssignTourImageItineraryRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new AssignTourImageItineraryCommand(
                    tourId,
                    imageId,
                    request.ItineraryId,
                    request.ItineraryIds
                ),
                ct
            )
        );

    [HttpPut("{imageId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(TourImageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourImageResponse>> UpdateAltText(
        Guid tourId,
        Guid imageId,
        [FromBody] UpdateTourImageAltTextRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateTourImageAltTextCommand(tourId, imageId, request.AltText),
                ct
            )
        );

    [HttpPut("{imageId:guid}/cover")]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(TourImageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourImageResponse>> SetCover(
        Guid tourId,
        Guid imageId,
        CancellationToken ct
    ) => Ok(await sender.Send(new SetTourImageCoverCommand(tourId, imageId), ct));

    /// <summary>
    /// El body llega con `?? []` a propósito: un body {} llega como null y MVC lo convertiría en 400
    /// antes de que corra el NotEmpty del validador, dejando esa regla muerta en runtime. Es la
    /// lección del commit 1dc8154.
    /// </summary>
    [HttpPut("order")]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(List<TourImageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourImageResponse>>> Reorder(
        Guid tourId,
        [FromBody] ReorderTourImagesRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new ReorderTourImagesCommand(tourId, request.ImageIds ?? []), ct));

    [HttpDelete("{imageId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid tourId,
        Guid imageId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteTourImageCommand(tourId, imageId), ct);
        return Ok(new MessageResponse("Imagen eliminada."));
    }
}
