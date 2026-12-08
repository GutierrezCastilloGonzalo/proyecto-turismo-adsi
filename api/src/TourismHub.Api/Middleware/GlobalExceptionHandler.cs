using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Setup.Domain.Exceptions;
using TourismHub.Api.Errors;

namespace TourismHub.Api.Middleware;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var problemDetails = exception switch
        {
            ValidationException validationException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Error de validación",
                Detail = validationException.Errors.Any()
                    ? string.Join("; ", validationException.Errors.Select(e => e.ErrorMessage))
                    : validationException.Message,
            },
            IdentityLookup.Domain.Exceptions.NotFoundException lookupNotFound => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = lookupNotFound.Title ?? "Registro no encontrado",
                Detail = lookupNotFound.Message,
            },
            IdentityLookup.Domain.Exceptions.ExternalServiceUnavailableException externalUnavailable =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = externalUnavailable.Title ?? "Servicio no disponible",
                    Detail =
                        "El servicio de verificación de documentos no está disponible, intenta nuevamente en unos minutos.",
                },
            IdentityLookup.Domain.Exceptions.DomainException lookupDomain => new ProblemDetails
            {
                Status = lookupDomain.StatusCode.HasValue
                    ? (int)lookupDomain.StatusCode.Value
                    : StatusCodes.Status422UnprocessableEntity,
                Title = lookupDomain.Title ?? "Operación no permitida",
                Detail = lookupDomain.Message,
            },
            NotFoundException notFoundException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = notFoundException.Title ?? "Registro no encontrado",
                Detail = notFoundException.Message,
            },
            ConflictException conflictException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = conflictException.Title ?? "Conflicto",
                Detail = conflictException.Message,
            },
            DomainException domainException => new ProblemDetails
            {
                Status = domainException.StatusCode.HasValue
                    ? (int)domainException.StatusCode.Value
                    : StatusCodes.Status422UnprocessableEntity,
                Title = domainException.Title ?? "Operación no permitida",
                Detail = domainException.Message,
            },
            DbUpdateException dbUpdate
                when TryMapForeignKeyViolation(dbUpdate, out var fkProblem) => fkProblem,
            DbUpdateException dbUpdate
                when TryMapUniqueViolation(dbUpdate, out var uniqueProblem) => uniqueProblem,
            _ when ConcurrencyConflict.IsConcurrencyAbort(exception) => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = ConcurrencyConflict.Title,
                Detail = ConcurrencyConflict.Detail,
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Error interno",
                Detail = environment.IsDevelopment()
                    ? exception.ToString()
                    : "Ocurrió un error inesperado. Por favor intenta de nuevo.",
            },
        };

        var status = problemDetails.Status!.Value;
        var traceId = httpContext.TraceIdentifier;

        if (status >= 500)
        {
            logger.LogError(
                exception,
                "Unhandled {ExceptionType} for {Method} {Path} → {StatusCode} TraceId={TraceId}",
                exception.GetType().Name,
                httpContext.Request.Method,
                httpContext.Request.Path.Value,
                status,
                traceId
            );
        }
        else
        {
            logger.LogWarning(
                exception,
                "Handled {ExceptionType} for {Method} {Path} → {StatusCode} TraceId={TraceId}",
                exception.GetType().Name,
                httpContext.Request.Method,
                httpContext.Request.Path.Value,
                status,
                traceId
            );
        }

        problemDetails.Extensions["traceId"] = traceId;
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static bool TryMapForeignKeyViolation(
        DbUpdateException exception,
        out ProblemDetails problem
    )
    {
        problem = null!;
        if (
            exception.InnerException
            is not PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } pg
        )
            return false;

        var detail = ForeignKeyDeleteConstraintMap.TryGetMessage(pg.ConstraintName, out var mapped)
            ? mapped
            : ForeignKeyDeleteConstraintMap.FallbackDetail(pg.TableName);

        problem = new ProblemDetails
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = DeleteConflictMessages.Title,
            Detail = detail,
        };
        return true;
    }

    private static bool TryMapUniqueViolation(
        DbUpdateException exception,
        out ProblemDetails problem
    )
    {
        problem = null!;
        if (
            exception.InnerException
            is not PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
        )
            return false;

        var detail = UniqueConstraintMap.TryGetMessage(pg.ConstraintName, out var mapped)
            ? mapped
            : UniqueConstraintMap.FallbackDetail();

        problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = UniqueConstraintMessages.Title,
            Detail = detail,
        };
        return true;
    }
}
