using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Queries;
using Sales.Domain.Authorization.Resources;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/dashboard/sales")]
[Tags("SalesDashboard")]
[Authorize]
public sealed class SalesDashboardController(ISender sender) : ControllerBase
{
    [HttpGet("kpis")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(SalesKpisResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesKpisResponse>> GetKpis(
        [FromQuery] GetSalesKpisQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("evolution")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<SalesEvolutionPointResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<IReadOnlyList<SalesEvolutionPointResponse>>> GetEvolution(
        [FromQuery] GetSalesEvolutionQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("currency-distribution")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<CurrencyDistributionItemResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<
        ActionResult<IReadOnlyList<CurrencyDistributionItemResponse>>
    > GetCurrencyDistribution(
        [FromQuery] GetSalesCurrencyDistributionQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("sellers")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<TopSellerItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TopSellerItemResponse>>> GetTopSellers(
        [FromQuery] GetTopSellersQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("top-tours")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<TopTourItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TopTourItemResponse>>> GetTopTours(
        [FromQuery] GetTopToursQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("customers")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(CustomerDemographicsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDemographicsResponse>> GetCustomers(
        [FromQuery] GetCustomerDemographicsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));
}
