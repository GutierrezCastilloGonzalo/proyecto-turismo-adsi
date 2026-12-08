using System.Reflection;
using Auth.Api.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;
using Purchases.Api.Controllers;

namespace Purchases.IntegrationTests;

/// <summary>
/// Rutas y permisos de pagos sin levantar el host: cada acción responde en la ruta pactada con el
/// admin y pide su permiso <c>SupplierPayment:*</c>. El Asesor no tiene ninguno; si una acción
/// pidiera un permiso de <c>PurchaseOrder</c>, le abriría los pagos.
/// </summary>
public sealed class SupplierPaymentsRoutesTests
{
    [Theory]
    [InlineData(
        nameof(SupplierPaymentsController.SearchPayables),
        "GET",
        "payables",
        "SupplierPayment:ViewResource"
    )]
    [InlineData(
        nameof(SupplierPaymentsController.Register),
        "POST",
        "purchase-orders/{id:guid}/payments",
        "SupplierPayment:Create"
    )]
    [InlineData(
        nameof(SupplierPaymentsController.Void),
        "POST",
        "supplier-payments/{paymentId:guid}/void",
        "SupplierPayment:Void"
    )]
    [InlineData(
        nameof(SupplierPaymentsController.AttachReceipt),
        "POST",
        "supplier-payments/{paymentId:guid}/receipt",
        "SupplierPayment:Create"
    )]
    public void Action_AnswersOnItsRoute_WithItsPermission(
        string action,
        string verb,
        string template,
        string permission
    )
    {
        var method = typeof(SupplierPaymentsController).GetMethod(action)!;

        var route = Assert.Single(method.GetCustomAttributes<HttpMethodAttribute>());
        Assert.Equal(verb, Assert.Single(route.HttpMethods));
        Assert.Equal(template, route.Template);
        var policy = Assert
            .Single(method.GetCustomAttributes<AuthorizePermissionAttribute>())
            .Policy;
        Assert.EndsWith(permission, policy);
    }
}
