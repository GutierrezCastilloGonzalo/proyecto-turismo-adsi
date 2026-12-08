using FluentValidation;
using IdentityLookup.Application;
using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Domain.Services;
using MediatR;

namespace IdentityLookup.Application.Features.SunatContributors;

/// <summary>
/// Pasar <c>ForceRefresh = true</c> para re-consultar SUNAT/API Peru y actualizar el cache
/// aunque ya exista un hit (Status/Condition pueden cambiar con el tiempo). Independientemente
/// de este flag, un cache más viejo que <see cref="FindSunatContributorByRucQueryHandler.StalenessDays"/>
/// también se refresca.
/// </summary>
public record FindSunatContributorByRucQuery(string Ruc, bool ForceRefresh = false)
    : IRequest<SunatContributorResponse>;

public class FindSunatContributorByRucQueryValidator
    : AbstractValidator<FindSunatContributorByRucQuery>
{
    public FindSunatContributorByRucQueryValidator()
    {
        RuleFor(x => x.Ruc)
            .NotEmpty()
            .Length(11)
            .Matches(@"^\d{11}$")
            .WithMessage("El RUC debe tener exactamente 11 dígitos numéricos.");
    }
}

public class FindSunatContributorByRucQueryHandler(
    ISunatContributorCacheRepository repository,
    ILegalRepresentativeCacheRepository representativeRepository,
    IRucLookupService lookupService,
    IIdentityLookupUnitOfWork uow
) : IRequestHandler<FindSunatContributorByRucQuery, SunatContributorResponse>
{
    /// <summary>Umbral pasivo de staleness: un cache más viejo se refresca aunque no se pida ForceRefresh.</summary>
    public const int StalenessDays = 30;

    private static bool IsStale(SunatContributorCache cached) =>
        cached.LastSunatSyncAt is null
        || DateTimeOffset.UtcNow - cached.LastSunatSyncAt.Value > TimeSpan.FromDays(StalenessDays);

    public static async Task<SunatContributorCache> Execute(
        FindSunatContributorByRucQuery request,
        ISunatContributorCacheRepository repository,
        ILegalRepresentativeCacheRepository representativeRepository,
        IRucLookupService lookupService,
        CancellationToken ct
    )
    {
        var cached = await repository.FindByRucAsync(request.Ruc, ct);
        if (cached is not null && !request.ForceRefresh && !IsStale(cached))
            return cached;

        var fresh = await lookupService.FetchByRucAsync(request.Ruc, ct);
        if (fresh is null)
        {
            // Refresh best-effort: si SUNAT/API Peru falla, mantener el cache existente
            // (si lo hay) en vez de perder los datos.
            if (cached is not null)
                return cached;

            throw new DomainException(
                $"No se pudo resolver el RUC {request.Ruc}. "
                    + "Verifique que el número sea correcto y que SUNAT/API Peru esté disponible."
            );
        }

        if (cached is null)
        {
            repository.Add(fresh);
            return fresh;
        }

        cached.MergeFromFresh(fresh);

        // Reemplazar representantes legales: borrar los viejos + insertar clones frescos con
        // FK = cached.Id (los items de `fresh` vienen del scraper con FK = Guid.Empty y no se
        // pueden adjuntar directo a la nav de un parent trackeado — ver comentario en
        // SunatContributorCache.MergeFromFresh).
        foreach (var old in cached.LegalRepresentatives)
            representativeRepository.Remove(old);

        foreach (var rep in fresh.LegalRepresentatives)
            representativeRepository.Add(
                new LegalRepresentativeCache(
                    rep.DocumentType,
                    rep.DocumentNumber,
                    rep.Name,
                    rep.Position,
                    rep.DateFrom,
                    cached.Id
                )
            );

        return cached;
    }

    public async Task<SunatContributorResponse> Handle(
        FindSunatContributorByRucQuery request,
        CancellationToken ct
    )
    {
        var entity = await Execute(
            request,
            repository,
            representativeRepository,
            lookupService,
            ct
        );
        await uow.SaveChangesAsync(ct);
        return entity.ToResponse();
    }
}
