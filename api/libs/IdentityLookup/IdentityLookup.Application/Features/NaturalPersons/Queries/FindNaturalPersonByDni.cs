using FluentValidation;
using IdentityLookup.Application;
using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Domain.Services;
using MediatR;

namespace IdentityLookup.Application.Features.NaturalPersons;

/// <summary>
/// Pasar <c>ForceRefresh = true</c> para re-consultar RENIEC/API Peru y actualizar el cache
/// aunque ya exista un hit. Independientemente de este flag, un cache más viejo que
/// <see cref="FindNaturalPersonByDniQueryHandler.StalenessDays"/> también se refresca.
/// </summary>
public record FindNaturalPersonByDniQuery(string Dni, bool ForceRefresh = false)
    : IRequest<ReniecCacheResponse>;

public class FindNaturalPersonByDniQueryValidator : AbstractValidator<FindNaturalPersonByDniQuery>
{
    public FindNaturalPersonByDniQueryValidator()
    {
        RuleFor(x => x.Dni)
            .NotEmpty()
            .Length(8)
            .Matches(@"^\d{8}$")
            .WithMessage("El DNI debe tener exactamente 8 dígitos numéricos.");
    }
}

public class FindNaturalPersonByDniQueryHandler(
    INaturalPersonCacheRepository repository,
    IDniLookupService lookupService,
    IIdentityLookupUnitOfWork uow
) : IRequestHandler<FindNaturalPersonByDniQuery, ReniecCacheResponse>
{
    /// <summary>Umbral pasivo de staleness: un cache más viejo se refresca aunque no se pida ForceRefresh.</summary>
    public const int StalenessDays = 30;

    private static bool IsStale(NaturalPersonCache cached) =>
        DateTimeOffset.UtcNow - (cached.UpdatedAt ?? cached.CreatedAt)
        > TimeSpan.FromDays(StalenessDays);

    public static async Task<NaturalPersonCache> Execute(
        FindNaturalPersonByDniQuery request,
        INaturalPersonCacheRepository repository,
        IDniLookupService lookupService,
        CancellationToken ct
    )
    {
        var cached = await repository.FindByDniAsync(request.Dni, ct);
        if (cached is not null && !request.ForceRefresh && !IsStale(cached))
            return cached;

        var lookupResult = await lookupService.FetchNameByDniAsync(request.Dni, ct);
        if (lookupResult is null)
        {
            // Refresh best-effort: si RENIEC/API Peru falla, mantener el cache existente
            // (si lo hay) en vez de perder los datos.
            if (cached is not null)
                return cached;

            throw new DomainException(
                $"No se pudo resolver el DNI {request.Dni}. "
                    + "Verifique que el número sea correcto y que RENIEC/API Peru esté disponible."
            );
        }

        // Re-check: the SUNAT scraping side-effect (PopulateNaturalPersonCacheFromHtml)
        // may have already Added a NaturalPersonCache for this DNI to the change tracker
        // while we waited for the RENIEC API call. FindByDniAsync queries the DB but won't
        // see unflushed Added entities, so we use FindByDniIncludingLocalAsync.
        var current = await repository.FindByDniIncludingLocalAsync(request.Dni, ct) ?? cached;
        if (current is not null)
        {
            var fresh = new NaturalPersonCache(
                request.Dni,
                lookupResult.Names,
                lookupResult.PaternalSurname,
                lookupResult.MaternalSurname,
                lookupResult.FullName
            );
            current.MergeFromFresh(fresh);
            return current;
        }

        var person = new NaturalPersonCache(
            request.Dni,
            lookupResult.Names,
            lookupResult.PaternalSurname,
            lookupResult.MaternalSurname,
            lookupResult.FullName
        );
        repository.Add(person);
        return person;
    }

    public async Task<ReniecCacheResponse> Handle(
        FindNaturalPersonByDniQuery request,
        CancellationToken ct
    )
    {
        var person = await Execute(request, repository, lookupService, ct);
        await uow.SaveChangesAsync(ct);
        return person.ToResponse();
    }
}
