using FluentValidation;
using IdentityLookup.Application;
using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Enums;
using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Domain.Services;
using IdentityLookup.Domain.ValueObjects;
using MediatR;

namespace IdentityLookup.Application.Features.SunatContributors;

/// <summary>
/// Lookup independiente que obtiene TODOS los establecimientos (domicilio fiscal + anexos)
/// de un contribuyente por RUC y los cachea en <see cref="LegalEstablishmentCache"/>.
/// Si ya existen en cache, los retorna directamente.
/// Pasar <c>ForceRefresh = true</c> para re-consultar SUNAT y actualizar el cache.
/// </summary>
public record FetchEstablishmentsByRucQuery(string Ruc, bool ForceRefresh = false)
    : IRequest<List<SunatEstablishmentSnapshot>>;

public class FetchEstablishmentsByRucQueryValidator
    : AbstractValidator<FetchEstablishmentsByRucQuery>
{
    public FetchEstablishmentsByRucQueryValidator()
    {
        RuleFor(x => x.Ruc)
            .NotEmpty()
            .Length(11)
            .Matches(@"^\d{11}$")
            .WithMessage("El RUC debe tener exactamente 11 dígitos numéricos.");
    }
}

public class FetchEstablishmentsByRucQueryHandler(
    ISunatContributorCacheRepository contributorCacheRepo,
    ILegalEstablishmentCacheRepository establishmentCacheRepo,
    IRucLookupService lookupService,
    IIdentityLookupUnitOfWork uow
) : IRequestHandler<FetchEstablishmentsByRucQuery, List<SunatEstablishmentSnapshot>>
{
    public async Task<List<SunatEstablishmentSnapshot>> Handle(
        FetchEstablishmentsByRucQuery request,
        CancellationToken ct
    )
    {
        // 1. Asegurar que el contribuyente esté cacheado.
        var contributor = await contributorCacheRepo.FindByRucAsync(request.Ruc, ct);
        if (contributor is null)
        {
            var fresh =
                await lookupService.FetchByRucAsync(request.Ruc, ct)
                ?? throw new DomainException(
                    $"No se pudo resolver el RUC {request.Ruc}. "
                        + "Verifique que el número sea correcto y que SUNAT/API Peru esté disponible."
                );
            contributorCacheRepo.Add(fresh);
            await uow.SaveChangesAsync(ct);
            contributor = fresh;
        }

        // 2. ¿Ya tenemos establecimientos cacheados y no se pide refresh?
        var cached = await establishmentCacheRepo.ListByContributorIdAsync(contributor.Id, ct);

        if (cached.Count > 0 && !request.ForceRefresh)
            return cached.Select(ToSnapshot).ToList();

        // 3. Fetch establecimientos (scraping SUNAT → API Peru fallback).
        var results = await lookupService.FetchAllEstablishmentsAsync(request.Ruc, ct);
        if (results.Count == 0)
            return cached.Select(ToSnapshot).ToList(); // Mantener cache viejo si el fetch falla

        // 4. Reemplazar cache: borrar viejos + insertar frescos.
        foreach (var old in cached)
            establishmentCacheRepo.Remove(old);

        foreach (var est in results)
        {
            var isFiscal = est.SunatCode == "0000";
            establishmentCacheRepo.Add(
                new LegalEstablishmentCache(
                    sunatCode: est.SunatCode,
                    category: isFiscal
                        ? EstablishmentCategory.FiscalDomicile
                        : EstablishmentCategory.AnnexEstablishment,
                    establishmentType: EstablishmentTypeInfo.ParseFromSunatRaw(
                        est.EstablishmentTypeRaw
                    ),
                    establishmentTypeRaw: est.EstablishmentTypeRaw,
                    address: est.Address,
                    fullAddress: est.FullAddress,
                    department: est.Department,
                    province: est.Province,
                    district: est.District,
                    ubigeoSunat: est.UbigeoSunat,
                    economicActivity: est.EconomicActivity,
                    sunatContributorCacheId: contributor.Id
                )
            );
        }

        await uow.SaveChangesAsync(ct);

        // 5. Re-leer del cache para tener los IDs asignados.
        var saved = await establishmentCacheRepo.ListByContributorIdAsync(contributor.Id, ct);

        return saved.Select(ToSnapshot).ToList();
    }

    private static SunatEstablishmentSnapshot ToSnapshot(LegalEstablishmentCache e) =>
        new(
            Id: e.Id,
            SunatCode: e.SunatCode,
            Category: EstablishmentCategoryInfo.From(e.Category),
            EstablishmentType: e.EstablishmentType is { } type
                ? EstablishmentTypeInfo.From(type)
                : null,
            EstablishmentTypeRaw: e.EstablishmentTypeRaw,
            Address: e.Address,
            FullAddress: e.FullAddress,
            Department: e.Department,
            Province: e.Province,
            District: e.District,
            UbigeoSunat: e.UbigeoSunat,
            EconomicActivity: e.EconomicActivity
        );
}
