using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Passengers.Application.PassengerDocuments.Commands;
using Passengers.Application.PassengerDocuments.Dtos;
using Passengers.Application.PassengerDocuments.Queries;
using Passengers.Domain.Authorization.Resources;
using Passengers.Domain.Enums;
using Storage.Presentation;

namespace Passengers.Api.Controllers;

/// <summary>
/// La bóveda de documentos de un pasajero. Colección hija: el passengerId viaja en la ruta y nunca
/// en el body, con permisos propios (PassengerDocument) — quien sube pasaportes no tiene por qué
/// poder editar la ficha del pasajero.
/// </summary>
[ApiController]
[Route("api/passengers/{passengerId:guid}/documents")]
[Tags("Documentos de pasajero")]
[Authorize]
public sealed class PassengerDocumentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("PassengerDocument", PassengerDocumentResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<PassengerDocumentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PassengerDocumentResponse>>> List(
        Guid passengerId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetPassengerDocumentsQuery(passengerId), ct));

    /// <summary>
    /// Multipart: el archivo llega como IFormFile y el resto de campos como texto del mismo
    /// formulario.
    /// </summary>
    [HttpPost]
    [AuthorizePermission("PassengerDocument", PassengerDocumentResource.Actions.Upload)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(PassengerDocumentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PassengerDocumentResponse>> Upload(
        Guid passengerId,
        IFormFile file,
        [FromForm] PassengerDocumentType documentType,
        [FromForm] string? documentNumber,
        [FromForm] DateOnly? expirationDate,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new UploadPassengerDocumentCommand(
                passengerId,
                documentType,
                documentNumber,
                expirationDate,
                await file.ToStorageDtoAsync(ct)
            ),
            ct
        );
        return Created($"/api/passengers/{passengerId}/documents/{response.Id}", response);
    }

    [HttpPut("{documentId:guid}")]
    [AuthorizePermission("PassengerDocument", PassengerDocumentResource.Actions.Upload)]
    [ProducesResponseType(typeof(PassengerDocumentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PassengerDocumentResponse>> UpdateMetadata(
        Guid passengerId,
        Guid documentId,
        [FromBody] UpdatePassengerDocumentMetadataRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdatePassengerDocumentMetadataCommand(
                    passengerId,
                    documentId,
                    request.DocumentType,
                    request.DocumentNumber,
                    request.ExpirationDate
                ),
                ct
            )
        );

    [HttpDelete("{documentId:guid}")]
    [AuthorizePermission("PassengerDocument", PassengerDocumentResource.Actions.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid passengerId, Guid documentId, CancellationToken ct)
    {
        await sender.Send(new DeletePassengerDocumentCommand(passengerId, documentId), ct);
        return NoContent();
    }
}
