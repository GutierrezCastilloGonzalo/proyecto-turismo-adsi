using Pricing.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.UnitTests.Domain;

public sealed class TourVariantSignatureTests
{
    [Fact]
    public void BuildSignature_IsIndependentOfOrder()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        Assert.Equal(TourVariant.BuildSignature([a, b, c]), TourVariant.BuildSignature([c, a, b]));
    }

    [Fact]
    public void BuildSignature_DiffersForDifferentCombinations()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        Assert.NotEqual(TourVariant.BuildSignature([a]), TourVariant.BuildSignature([b]));
        Assert.NotEqual(TourVariant.BuildSignature([a]), TourVariant.BuildSignature([a, b]));
    }

    [Fact]
    public void BuildSignature_IsEmpty_WhenTourDoesNotVary()
    {
        Assert.Equal(string.Empty, TourVariant.BuildSignature([]));
    }

    [Fact]
    public void BuildSignature_Throws_OnRepeatedValue()
    {
        var a = Guid.NewGuid();

        Assert.Throws<DomainException>(() => TourVariant.BuildSignature([a, a]));
    }

    [Fact]
    public void BuildSignature_Throws_OnEmptyGuid()
    {
        Assert.Throws<DomainException>(() => TourVariant.BuildSignature([Guid.Empty]));
    }

    [Fact]
    public void Constructor_StoresSignatureForTheGivenCombination()
    {
        var tourId = Guid.NewGuid();
        var values = new[] { Guid.NewGuid(), Guid.NewGuid() };

        var variant = new TourVariant(tourId, values);

        Assert.Equal(tourId, variant.TourId);
        Assert.Equal(TourVariant.BuildSignature(values), variant.CombinationSignature);
        Assert.True(variant.IsActive);
    }
}
