using FluentValidation;
using MediatR;
using Operations.Application.Incidents.Dtos;
using Operations.Domain.Entities;
using Operations.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Operations.Application.Incidents.Queries;

public sealed class GetIncidentsQuery : PagedRequest, IRequest<PagedResponse<IncidentResponse>>
{
    /// <summary>Filtro opcional por estado — el Monitor de Incidencias arranca mostrando todo.</summary>
    public string? Status { get; set; }
}

public sealed class GetIncidentsQueryValidator : AbstractValidator<GetIncidentsQuery>
{
    private static readonly string[] AllowedSort = ["incidentDate", "status", "createdAt"];

    public GetIncidentsQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => Incident.AllowedStatuses.Contains(status))
            .When(x => x.Status is not null)
            .WithMessage(
                $"El estado debe ser uno de: {string.Join(", ", Incident.AllowedStatuses)}."
            );
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetIncidentsQueryHandler(
    IIncidentRepository incidents,
    IValidator<GetIncidentsQuery> validator
) : IRequestHandler<GetIncidentsQuery, PagedResponse<IncidentResponse>>
{
    public async Task<PagedResponse<IncidentResponse>> Handle(
        GetIncidentsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await incidents.FindManyPagedAsync(
            request,
            x => x.ToResponse(),
            query => request.Status is null ? query : query.Where(x => x.Status == request.Status),
            ct
        );
    }
}
