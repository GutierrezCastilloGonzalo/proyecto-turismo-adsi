using I18n.Domain.Entities;
using Sales.Application;

namespace Sales.UnitTests.Application;

public sealed class BookingTextResolverTests
{
    private const string Type = "Tour";
    private const string Field = "name";

    private static EntityTranslation Row(Guid id, string locale, string value) =>
        new(Type, id, locale, Field, value);

    private static BookingTextResolver.Finder FinderOver(List<EntityTranslation> all) =>
        (_, ids, locales, _) =>
            Task.FromResult(
                all.Where(x =>
                        ids.Contains(x.EntityId)
                        && (
                            locales is null
                            || locales.Contains(x.Locale, StringComparer.OrdinalIgnoreCase)
                        )
                    )
                    .ToList()
            );

    [Fact]
    public async Task Prefers_the_requested_locale()
    {
        var id = Guid.NewGuid();
        var find = FinderOver([Row(id, "es", "Camino Inca"), Row(id, "en", "Inca Trail")]);

        var names = await BookingTextResolver.ResolveAsync(
            find,
            Type,
            [id],
            Field,
            "en",
            CancellationToken.None
        );

        Assert.Equal("Inca Trail", names[id]);
    }

    [Fact]
    public async Task Falls_back_to_admin_locale()
    {
        var id = Guid.NewGuid();
        var find = FinderOver([Row(id, "es", "Camino Inca")]);

        var names = await BookingTextResolver.ResolveAsync(
            find,
            Type,
            [id],
            Field,
            "en",
            CancellationToken.None
        );

        Assert.Equal("Camino Inca", names[id]);
    }

    [Fact]
    public async Task Falls_back_to_any_locale()
    {
        var id = Guid.NewGuid();
        var find = FinderOver([Row(id, "pt", "Trilha Inca")]);

        var names = await BookingTextResolver.ResolveAsync(
            find,
            Type,
            [id],
            Field,
            "en",
            CancellationToken.None
        );

        Assert.Equal("Trilha Inca", names[id]);
    }

    [Fact]
    public async Task Missing_entities_are_absent_not_empty()
    {
        var id = Guid.NewGuid();
        var find = FinderOver([]);

        var names = await BookingTextResolver.ResolveAsync(
            find,
            Type,
            [id],
            Field,
            "en",
            CancellationToken.None
        );

        Assert.False(names.ContainsKey(id));
    }

    [Fact]
    public async Task Ignores_other_fields()
    {
        var id = Guid.NewGuid();
        var find = FinderOver([new EntityTranslation(Type, id, "en", "description", "x")]);

        var names = await BookingTextResolver.ResolveAsync(
            find,
            Type,
            [id],
            Field,
            "en",
            CancellationToken.None
        );

        Assert.Empty(names);
    }
}
