using System.Reflection;
using Auth.Api.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Purchases.Api.Controllers;
using Purchases.Application.PurchaseOrders.Queries;

namespace Purchases.IntegrationTests;

/// <summary>
/// El listado de órdenes sin levantar el host: responde en <c>GET api/purchase-orders</c> con
/// <c>PurchaseOrder:ViewResource</c> (el Asesor lo tiene) y el query string se arma con las
/// propiedades públicas de <see cref="SearchPurchaseOrdersQuery"/>, que son exactamente los
/// parámetros que publica OpenAPI.
/// </summary>
public sealed class PurchaseOrdersRoutesTests
{
    [Fact]
    public void Search_AnswersOnGetPurchaseOrders_WithTheViewPermission()
    {
        var method = typeof(PurchaseOrdersController).GetMethod(
            nameof(PurchaseOrdersController.Search)
        )!;

        var route = Assert.Single(method.GetCustomAttributes<HttpMethodAttribute>());
        Assert.Equal("GET", Assert.Single(route.HttpMethods));
        Assert.Equal("purchase-orders", route.Template);
        var policy = Assert
            .Single(method.GetCustomAttributes<AuthorizePermissionAttribute>())
            .Policy;
        Assert.EndsWith("PurchaseOrder:ViewResource", policy);
        Assert.NotNull(method.GetParameters()[0].GetCustomAttribute<FromQueryAttribute>());
    }

    [Fact]
    public void SearchQuery_BindsOnlySupplierStatusAndPaging() =>
        Assert.Equal(
            new[] { "Page", "PageSize", "Status", "SupplierId" },
            typeof(SearchPurchaseOrdersQuery)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => p.Name)
                .Order()
        );
}
