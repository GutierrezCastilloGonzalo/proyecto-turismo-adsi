using Auth.Application.Authorization;
using Auth.Application.Dtos;
using Auth.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/permissions")]
[Tags("Permissions")]
public sealed class PermissionsController : ControllerBase
{
    /// <summary>Catálogo de resources/actions disponibles para armar roles (y codegen del front).</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<ResourceDefinitionDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ResourceDefinitionDto>> List() =>
        Ok(PermissionsCatalog.AllResources);

    /// <summary>
    /// Módulos de dominio (<see cref="Auth.Domain.Authorization.IPermissionModule"/>)
    /// para agrupar el picker de roles. No es el catálogo de apps del launcher.
    /// </summary>
    [HttpGet("modules")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PermissionModulesCatalogDto), StatusCodes.Status200OK)]
    public ActionResult<PermissionModulesCatalogDto> ListModules()
    {
        var catalog = PermissionModulesCatalogBuilder.Build();
        return Ok(
            new PermissionModulesCatalogDto(
                catalog
                    .Modules.Select(m => new PermissionModuleDescriptorDto(
                        m.Id,
                        m.Label,
                        m.Description,
                        m.Order,
                        m.IconKey,
                        m.RouteKey,
                        m.Resources
                    ))
                    .ToList()
            )
        );
    }
}
