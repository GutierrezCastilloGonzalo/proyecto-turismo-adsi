using Catalog.Domain.Entities;
using Catalog.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.UnitTests.TourLinks;

/// <summary>
/// ReplaceForTourAsync exige que cada vínculo pertenezca al tour del parámetro antes de tocar la
/// base de datos: la comprobación corre antes que cualquier query, así que un DbContext nulo
/// alcanza para probarla sin depender de Postgres real.
/// </summary>
public sealed class TourLinkReplaceGuardTests
{
    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Guid OtherTourId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly Guid RecommendationId = Guid.NewGuid();

    [Fact]
    public async Task TourServiceRepository_rechaza_un_vinculo_de_otro_tour()
    {
        var repo = new TourServiceRepository(null!);
        var ajeno = new TourService(OtherTourId, ServiceId, true);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            repo.ReplaceForTourAsync(TourId, [ajeno])
        );

        Assert.Equal("Todos los vínculos deben pertenecer al tour indicado.", ex.Message);
    }

    [Fact]
    public async Task TourRecommendationRepository_rechaza_un_vinculo_de_otro_tour()
    {
        var repo = new TourRecommendationRepository(null!);
        var ajeno = new TourRecommendation(OtherTourId, RecommendationId);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            repo.ReplaceForTourAsync(TourId, [ajeno])
        );

        Assert.Equal("Todos los vínculos deben pertenecer al tour indicado.", ex.Message);
    }
}
