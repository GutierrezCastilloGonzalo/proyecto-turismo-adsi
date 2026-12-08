using System.Net;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Auth.Api;
using I18n.Api;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using Realtime.Infrastructure;
using Scalar.AspNetCore;
using TourismHub.Api;
using TourismHub.Api.Middleware;
using TourismHub.Api.OpenApi;
using TourismHub.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// OWASP A05: Ocultar banner de servidor Kestrel para prevenir fingerprinting
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
});

// Core Services & Modules
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder
    .Services.AddControllers()
    .AddApplicationPart(typeof(Auth.Api.Controllers.AuthController).Assembly)
    .AddApplicationPart(typeof(EmailDelivery.Api.Controllers.EmailDeliveriesController).Assembly)
    .AddApplicationPart(typeof(Notifications.Api.Controllers.NotificationsController).Assembly)
    .AddApplicationPart(typeof(Catalog.Api.Controllers.CurrenciesController).Assembly)
    .AddApplicationPart(typeof(Pricing.Api.Controllers.ExchangeRatesController).Assembly)
    .AddApplicationPart(typeof(Suppliers.Api.Controllers.SupplierCategoriesController).Assembly)
    .AddApplicationPart(typeof(Sales.Api.Controllers.CustomersController).Assembly)
    .AddApplicationPart(typeof(Passengers.Api.Controllers.PassengersController).Assembly)
    .AddApplicationPart(typeof(I18n.Api.Controllers.EntityTranslationsController).Assembly)
    .AddApplicationPart(typeof(Correspondence.Api.Controllers.MailboxController).Assembly)
    .AddApplicationPart(typeof(Billing.Api.Controllers.PaymentsController).Assembly)
    .AddApplicationPart(typeof(Purchases.Api.Controllers.PurchaseOrdersController).Assembly)
    .AddApplicationPart(typeof(Operations.Api.Controllers.IncidentsController).Assembly)
    .AddApplicationPart(typeof(Assistant.Api.Controllers.AssistantController).Assembly)
    .AddApplicationPart(typeof(IdentityLookup.Presentation.DependencyInjection).Assembly)
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Infrastructure & Modules DI
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuthApi();
builder.Services.AddI18nPresentation();

// Rate Limiting (OWASP A07: Anti-Brute-Force & DoS protection)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/problem+json";
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry)
            ? (int)Math.Ceiling(retry.TotalSeconds)
            : 60;

        context.HttpContext.Response.Headers.RetryAfter = retryAfter.ToString();

        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                status = StatusCodes.Status429TooManyRequests,
                title = "Demasiadas solicitudes",
                detail = $"Has excedido el límite de solicitudes permitido. Intenta de nuevo en {retryAfter} segundos.",
            },
            cancellationToken: token
        );
    };

    // Política para Login: En desarrollo 100 por minuto para no bloquear pruebas; en prod 5 por minuto por IP
    options.AddPolicy(
        "auth-login",
        httpContext =>
        {
            var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
            return RateLimitPartition.GetFixedWindowLimiter(
                remoteIp,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = builder.Environment.IsDevelopment() ? 100 : 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                }
            );
        }
    );

    // Política para Reset de Contraseña: En desarrollo más flexible; en prod 3 cada 15m
    options.AddPolicy(
        "auth-password-reset",
        httpContext =>
        {
            var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
            return RateLimitPartition.GetFixedWindowLimiter(
                remoteIp,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = builder.Environment.IsDevelopment() ? 100 : 3,
                    Window = builder.Environment.IsDevelopment()
                        ? TimeSpan.FromMinutes(1)
                        : TimeSpan.FromMinutes(15),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                }
            );
        }
    );
    // Política para el asistente: Máximo 30 consultas cada 10 minutos por IP
    options.AddPolicy(
        "assistant-chat",
        httpContext =>
        {
            var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
            return RateLimitPartition.GetFixedWindowLimiter(
                remoteIp,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(10),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                }
            );
        }
    );
});

// CORS
var allowedOrigins = CorsPolicy.ResolveAllowedOrigins(builder.Configuration, builder.Environment);
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .WithExposedHeaders("Content-Disposition");
        }
        else
        {
            policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("Content-Disposition");
        }
    });
});

// OpenAPI & Docs
builder.Services.AddOpenApi(options =>
{
    // Publica en components.schemas los tipos marcados con [OpenApiExtraSchema] que ningún
    // endpoint retorna. Hoy es FileContentType: el catálogo de tipos de archivo aceptados es
    // del back, y sin esto el front lo repite a mano. Equivale al @ApiExtraModels de NestJS.
    options.AddDocumentTransformer(
        new ExtraSchemasDocumentTransformer([typeof(Storage.Domain.Enums.FileContentType).Assembly])
    );

    options.AddSchemaTransformer(
        (schema, context, _) =>
        {
            var type =
                Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;

            if (!type.IsEnum)
                return Task.CompletedTask;

            schema.Type = JsonSchemaType.String;
            schema.Enum =
            [
                .. type.GetFields(BindingFlags.Public | BindingFlags.Static)
                    .Select(f =>
                        (JsonNode)(
                            f.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
                            ?? f.Name
                        )
                    ),
            ];
            return Task.CompletedTask;
        }
    );
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "Tourism Hub API";
        options.Theme = ScalarTheme.Purple;
        options.ShowSidebar = true;
    });

    // Los VALORES de los catálogos que el front necesita conocer (hoy, los límites de cada
    // [FileConfig]). Va junto a MapOpenApi y sólo en Development por el mismo motivo que el
    // documento OpenAPI: es superficie de generación de contrato, la consume `pnpm generate`, y
    // el front commitea el resultado — en producción nadie lo pide.
    app.MapGet("/static-data.json", () => Results.Json(StaticDataPool.Value))
        .AllowAnonymous()
        .ExcludeFromDescription();
}

// OWASP A05: Security Headers
app.Use(
    async (context, next) =>
    {
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
        context.Response.Headers.Append(
            "Permissions-Policy",
            "geolocation=(), camera=(), microphone=()"
        );
        context.Response.Headers.Append(
            "Content-Security-Policy",
            "default-src 'none'; frame-ancestors 'none';"
        );
        await next();
    }
);

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseUserContext();

app.MapControllers();
app.MapHub<RealtimeHub>("/hubs/realtime");

// Health Check
app.MapGet(
        "/api/Health",
        () =>
            Results.Ok(
                new
                {
                    status = "Healthy",
                    service = "Tourism Hub API",
                    timestamp = DateTimeOffset.UtcNow,
                }
            )
    )
    .AllowAnonymous();

app.Run();
