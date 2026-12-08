using Catalog.Domain.Entities;
using Xunit;

namespace Catalog.UnitTests.Catalogs;

/// <summary>
/// Service y Recommendation son estructuralmente idénticos: sin columnas propias, el nombre vive
/// en i18n.entity_translations. Se prueban juntos porque comparten exactamente el contrato.
/// </summary>
public sealed class NamedCatalogEntityTests
{
    /// <summary>
    /// Ningún interceptor sella CreatedAt. Sin el factory queda en 0001-01-01 (-infinity en
    /// Postgres) y rompe el orden por defecto del repositorio.
    /// </summary>
    [Fact]
    public void Create_sella_CreatedAt_y_deja_activa_la_entidad()
    {
        var service = Service.Create();
        var recommendation = Recommendation.Create();

        Assert.NotEqual(default, service.CreatedAt);
        Assert.NotEqual(default, recommendation.CreatedAt);
        Assert.True(service.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.True(recommendation.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.True(service.IsActive);
        Assert.True(recommendation.IsActive);
        Assert.NotEqual(Guid.Empty, service.Id);
        Assert.NotEqual(Guid.Empty, recommendation.Id);
    }

    [Fact]
    public void Touch_marca_UpdatedAt_aunque_no_cambie_ninguna_columna()
    {
        var service = Service.Create();
        Assert.Null(service.UpdatedAt);

        service.Touch();

        Assert.NotNull(service.UpdatedAt);
    }

    [Fact]
    public void Deactivate_y_Activate_mueven_IsActive_y_DeletedAt()
    {
        var recommendation = Recommendation.Create();

        recommendation.Deactivate();
        Assert.False(recommendation.IsActive);
        Assert.NotNull(recommendation.DeletedAt);

        recommendation.Activate();
        Assert.True(recommendation.IsActive);
        Assert.Null(recommendation.DeletedAt);
    }
}
