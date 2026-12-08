using Auth.Api.Authorization;
using Catalog.Application.Services.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;
using Suppliers.Application.SupplierServices.Queries;
using Suppliers.Domain.Authorization.Resources;

namespace Suppliers.Api.Controllers;

/// <summary>
/// Catálogo de servicios ya tarifados por al menos un proveedor. Ruta separada de
/// <see cref="SupplierServicesController"/> (que cuelga de un proveedor puntual): esta lista al
/// revés, para el picker de servicio al cargar un costo de itinerario.
/// </summary>
[ApiController]
[Route("api/supplier-services/services")]
[Tags("SupplierServices")]
[Authorize]
public sealed class SupplierServiceCatalogController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("SupplierService", SupplierServiceResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<ServiceResponse>), StatusCodes.Status200OK)]
    public Task<PagedResponse<ServiceResponse>> List(
        [FromQuery] GetServicesWithSupplierRatesQuery query,
        CancellationToken ct
    ) => sender.Send(query, ct);
}
