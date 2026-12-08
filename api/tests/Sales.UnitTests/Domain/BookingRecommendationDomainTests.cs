using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.UnitTests.Domain;

public sealed class BookingRecommendationDomainTests
{
    private readonly Guid _bookingId = Guid.NewGuid();
    private readonly Guid _itemId = Guid.NewGuid();
    private readonly Guid _recId = Guid.NewGuid();

    [Fact]
    public void ForTour_copies_template_data_and_is_not_edited()
    {
        var rec = BookingRecommendation.ForTour(
            _bookingId,
            _itemId,
            _recId,
            "Llevar ropa abrigadora",
            1
        );

        Assert.Equal(_bookingId, rec.BookingId);
        Assert.Equal(_itemId, rec.BookingItemId);
        Assert.Equal(_recId, rec.RecommendationId);
        Assert.Equal("Llevar ropa abrigadora", rec.RecommendationText);
        Assert.Equal(1, rec.SortOrder);
        Assert.False(rec.IsEdited);
        Assert.True(rec.IsActive);
    }

    [Fact]
    public void Manual_recommendation_is_marked_edited()
    {
        var rec = BookingRecommendation.Manual(_bookingId, "Llevar pasaporte vigente", 2);

        Assert.Equal(_bookingId, rec.BookingId);
        Assert.Null(rec.BookingItemId);
        Assert.Null(rec.RecommendationId);
        Assert.Equal("Llevar pasaporte vigente", rec.RecommendationText);
        Assert.True(rec.IsEdited);
    }

    [Fact]
    public void Update_changes_text_and_marks_edited()
    {
        var rec = BookingRecommendation.ForTour(
            _bookingId,
            _itemId,
            _recId,
            "Llevar zapatillas",
            1
        );
        rec.Update("Llevar zapatillas de trekking impermeables");

        Assert.Equal("Llevar zapatillas de trekking impermeables", rec.RecommendationText);
        Assert.True(rec.IsEdited);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Text_is_required(string text)
    {
        var ex = Assert.Throws<DomainException>(() =>
            BookingRecommendation.ForTour(_bookingId, _itemId, _recId, text, 1)
        );
        Assert.Equal("El texto de la recomendación es obligatorio.", ex.Message);
    }
}
