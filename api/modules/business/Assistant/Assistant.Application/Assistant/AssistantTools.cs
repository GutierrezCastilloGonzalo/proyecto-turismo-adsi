using System.Text.Json;
using Billing.Application.PaymentHolders.Queries;
using Billing.Application.Payments.Queries;
using Catalog.Application.Itineraries.Queries;
using Catalog.Application.Tours.Queries;
using Operations.Application.Incidents.Queries;
using Pricing.Application.ExchangeRates.Queries;
using Sales.Application.Bookings.Queries;
using Sales.Application.Customers.Queries;
using Sales.Application.Dashboard.Queries;
using Sales.Application.Sellers.Queries;
using Suppliers.Application.Suppliers.Queries;

namespace Assistant.Application.Assistant;

/// <summary>
/// Catálogo de tools del asistente. Cada tool declara el permiso
/// <c>Resource:Action</c> que exige (el mismo que la UI) y cómo construir
/// el query MediatR de solo lectura correspondiente.
/// </summary>
public static class AssistantTools
{
    public sealed record Definition(
        string Name,
        string Description,
        string ParametersJson,
        string RequiredPermission,
        string AppRoute,
        string? IdArg = null
    );

    public static readonly IReadOnlyList<Definition> All =
    [
        new(
            "get_sales_kpis",
            "KPIs de ventas del periodo",
            """{"type":"object","properties":{"from":{"type":"string"},"to":{"type":"string"},"saleCurrency":{"type":"string"}},"required":["from","to"]}""",
            "Booking:ViewResource",
            "/dashboard"
        ),
        new(
            "search_bookings",
            "Busca reservas por texto o estado",
            """{"type":"object","properties":{"text":{"type":"string"},"status":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Booking:ViewResource",
            "/bookings"
        ),
        new(
            "get_booking_by_id",
            "Detalle de una reserva por Id",
            """{"type":"object","properties":{"id":{"type":"string"}},"required":["id"]}""",
            "Booking:ViewResource",
            "/bookings",
            "id"
        ),
        new(
            "search_customers",
            "Busca clientes por texto",
            """{"type":"object","properties":{"text":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Customer:ViewResource",
            "/customers"
        ),
        new(
            "get_customer_by_id",
            "Ficha de un cliente por Id",
            """{"type":"object","properties":{"id":{"type":"string"}},"required":["id"]}""",
            "Customer:ViewResource",
            "/customers",
            "id"
        ),
        new(
            "search_tours",
            "Busca tours por texto",
            """{"type":"object","properties":{"text":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Tour:ViewResource",
            "/tours"
        ),
        new(
            "get_tour_by_id",
            "Detalle de un tour por Id",
            """{"type":"object","properties":{"id":{"type":"string"}},"required":["id"]}""",
            "Tour:ViewResource",
            "/tours",
            "id"
        ),
        new(
            "get_tour_itinerary",
            "Itinerario día por día de un tour",
            """{"type":"object","properties":{"tourId":{"type":"string"}},"required":["tourId"]}""",
            "Tour:ViewResource",
            "/tours",
            "tourId"
        ),
        new(
            "search_sellers",
            "Busca asesores de venta por texto",
            """{"type":"object","properties":{"text":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Seller:ViewResource",
            "/sellers"
        ),
        new(
            "search_payments",
            "Abonos en bandeja de entrada, opcionalmente por estado",
            """{"type":"object","properties":{"text":{"type":"string"},"status":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Payment:ViewResource",
            "/billing"
        ),
        new(
            "search_receivables",
            "Cuentas por cobrar (solo con saldo por defecto)",
            """{"type":"object","properties":{"text":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "PaymentHolder:ViewResource",
            "/billing"
        ),
        new(
            "search_incidents",
            "Busca incidencias operativas, opcionalmente por estado",
            """{"type":"object","properties":{"text":{"type":"string"},"status":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Incident:ViewResource",
            "/incidents"
        ),
        new(
            "get_exchange_rate",
            "Tipo de cambio más reciente entre dos monedas",
            """{"type":"object","properties":{"baseCurrency":{"type":"string"},"targetCurrency":{"type":"string"}}}""",
            "ExchangeRate:ViewResource",
            "/exchange-rates"
        ),
        new(
            "search_suppliers",
            "Busca proveedores por texto",
            """{"type":"object","properties":{"text":{"type":"string"},"pageSize":{"type":"integer"}}}""",
            "Supplier:ViewResource",
            "/suppliers"
        ),
    ];

    internal static readonly string ToolsJson = BuildToolsJson();

    public static Definition? Find(string name) =>
        All.FirstOrDefault(t => t.Name.Equals(name, StringComparison.Ordinal));

    /// <summary>
    /// Ruta de la app para ver el resultado (ficha si los argumentos traen Id,
    /// listado en caso contrario). Null si la tool no declara ruta.
    /// </summary>
    public static string? BuildAppLink(Definition definition, string argumentsJson)
    {
        if (string.IsNullOrWhiteSpace(definition.AppRoute))
        {
            return null;
        }

        if (definition.IdArg is null)
        {
            return definition.AppRoute;
        }

        try
        {
            using var doc = JsonDocument.Parse(
                string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson
            );
            if (
                doc.RootElement.TryGetProperty(definition.IdArg, out var idProp)
                && idProp.ValueKind == JsonValueKind.String
                && Guid.TryParse(idProp.GetString(), out var id)
            )
            {
                return $"{definition.AppRoute}/{id:D}";
            }
        }
        catch (JsonException)
        {
            return definition.AppRoute;
        }

        return definition.AppRoute;
    }

    private static string BuildToolsJson()
    {
        using var doc = JsonDocument.Parse(
            "["
                + string.Join(
                    ",",
                    All.Select(t =>
                        $$"""{"type":"function","name":"{{t.Name}}","description":"{{t.Description}}","parameters":{{t.ParametersJson}}}"""
                    )
                )
                + "]"
        );
        return doc.RootElement.GetRawText();
    }

    internal static bool TryBuildQuery(LlmToolCall call, out object? query)
    {
        query = null;
        if (Find(call.Name) is null)
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(
                string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson
            );
            var root = doc.RootElement;

            switch (call.Name)
            {
                case "get_sales_kpis":
                    if (
                        !TryGetDate(root, "from", out var from)
                        || !TryGetDate(root, "to", out var to)
                    )
                    {
                        return false;
                    }
                    query = new GetSalesKpisQuery
                    {
                        From = from,
                        To = to,
                        SaleCurrency = TryGetString(root, "saleCurrency"),
                    };
                    return true;

                case "search_bookings":
                    query = new GetBookingsQuery
                    {
                        Search = TryGetString(root, "text"),
                        Status = TryGetString(root, "status"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "get_booking_by_id":
                    if (!TryGetGuid(root, "id", out var bookingId))
                    {
                        return false;
                    }
                    query = new GetBookingByIdQuery(bookingId);
                    return true;

                case "search_customers":
                    query = new GetCustomersQuery
                    {
                        Search = TryGetString(root, "text"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "get_customer_by_id":
                    if (!TryGetGuid(root, "id", out var customerId))
                    {
                        return false;
                    }
                    query = new GetCustomerByIdQuery(customerId);
                    return true;

                case "search_tours":
                    query = new GetToursQuery
                    {
                        Search = TryGetString(root, "text"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "get_tour_by_id":
                    if (!TryGetGuid(root, "id", out var tourId))
                    {
                        return false;
                    }
                    query = new GetTourByIdQuery(tourId);
                    return true;

                case "get_tour_itinerary":
                    if (!TryGetGuid(root, "tourId", out var itineraryTourId))
                    {
                        return false;
                    }
                    query = new GetItinerariesByTourQuery(itineraryTourId);
                    return true;

                case "search_sellers":
                    query = new GetSellersQuery
                    {
                        Search = TryGetString(root, "text"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "search_payments":
                    query = new SearchPaymentsQuery
                    {
                        Search = TryGetString(root, "text"),
                        Status = TryGetString(root, "status"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "search_receivables":
                    query = new SearchReceivablesQuery
                    {
                        Search = TryGetString(root, "text"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "search_incidents":
                    query = new GetIncidentsQuery
                    {
                        Search = TryGetString(root, "text"),
                        Status = TryGetString(root, "status"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                case "get_exchange_rate":
                    var baseCurrency = TryGetString(root, "baseCurrency");
                    var targetCurrency = TryGetString(root, "targetCurrency");
                    if (baseCurrency is null || targetCurrency is null)
                    {
                        return false;
                    }
                    query = new GetLatestExchangeRateQuery(
                        BaseCurrency: baseCurrency,
                        TargetCurrency: targetCurrency
                    );
                    return true;

                case "search_suppliers":
                    query = new GetSuppliersQuery
                    {
                        Search = TryGetString(root, "text"),
                        Page = 1,
                        PageSize = ClampPageSize(root),
                    };
                    return true;

                default:
                    return false;
            }
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryGetDate(JsonElement root, string name, out DateOnly date)
    {
        date = default;
        return root.TryGetProperty(name, out var prop)
            && prop.ValueKind == JsonValueKind.String
            && DateOnly.TryParse(prop.GetString(), out date);
    }

    private static bool TryGetGuid(JsonElement root, string name, out Guid value)
    {
        value = default;
        return root.TryGetProperty(name, out var prop)
            && prop.ValueKind == JsonValueKind.String
            && Guid.TryParse(prop.GetString(), out value);
    }

    private static int ClampPageSize(JsonElement root, int @default = 5)
    {
        if (
            root.TryGetProperty("pageSize", out var pageSizeProp)
            && pageSizeProp.ValueKind == JsonValueKind.Number
            && pageSizeProp.TryGetInt32(out var parsed)
        )
        {
            return Math.Clamp(parsed, 1, 10);
        }

        return @default;
    }

    private static string? TryGetString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = prop.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
