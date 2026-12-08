using I18n.Domain.Translatable;
using Xunit;

namespace I18n.UnitTests;

public class TranslatableRegistryTests
{
    [Theory]
    [InlineData("en", "en")]
    [InlineData("EN", "en")]
    [InlineData("  en  ", "en")]
    [InlineData("es", "es")]
    [InlineData("ES", "es")]
    public void CanonicalLocale_resuelve_la_forma_declarada(string input, string expected) =>
        Assert.Equal(expected, TranslatableRegistry.CanonicalLocale(input));

    /// <summary>
    /// 'fr' existe como idioma posible del negocio pero no está en LandingLocales:
    /// el registry es el SSOT de qué se puede traducir, no catalog.languages.
    /// </summary>
    [Theory]
    [InlineData("fr")]
    [InlineData("pt-BR")]
    [InlineData("")]
    [InlineData(null)]
    public void CanonicalLocale_devuelve_null_si_no_esta_declarado(string? input) =>
        Assert.Null(TranslatableRegistry.CanonicalLocale(input));

    [Fact]
    public void CanonicalField_devuelve_el_casing_del_registry() =>
        Assert.Equal("name", TranslatableRegistry.CanonicalField("Service", "NAME"));

    [Fact]
    public void IsAllowedField_distingue_entre_tipos()
    {
        Assert.True(TranslatableRegistry.IsAllowedField("Service", "name"));
        Assert.False(TranslatableRegistry.IsAllowedField("Service", "description"));
        Assert.True(TranslatableRegistry.IsAllowedField("Tour", "description"));
    }

    [Fact]
    public void IsTranslatable_rechaza_tipos_fuera_del_registry()
    {
        Assert.True(TranslatableRegistry.IsTranslatable("Tour"));
        Assert.True(TranslatableRegistry.IsTranslatable("Currency"));
        Assert.False(TranslatableRegistry.IsTranslatable("Foo"));
    }

    [Fact]
    public void El_registry_declara_las_entidades_traducibles() =>
        Assert.Equal(
            [
                "Tour",
                "Service",
                "Itinerary",
                "TourImage",
                "Recommendation",
                "TourCategory",
                "Destination",
                "Tag",
                "Currency",
                // Los ejes de variación y sus valores no tienen columna de nombre en pricing:
                // el texto visible vive acá, como el resto de catálogos.
                "VariantAttribute",
                "VariantAttributeValue",
            ],
            TranslatableRegistry.All.Select(e => e.EntityType).ToArray()
        );

    [Fact]
    public void TourImage_esta_declarado_con_su_campo_altText()
    {
        Assert.True(TranslatableRegistry.IsTranslatable("TourImage"));
        Assert.True(TranslatableRegistry.IsAllowedField("TourImage", "altText"));
        Assert.Equal("altText", TranslatableRegistry.CanonicalField("TourImage", "ALTTEXT"));

        // El alt es el único campo: agregarle otro sin tocar el admin lo dejaría invisible.
        Assert.Single(TranslatableRegistry.Require("TourImage").Fields);
    }
}
