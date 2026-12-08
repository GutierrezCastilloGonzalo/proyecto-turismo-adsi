using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.UnitTests.Domain;

public sealed class BookingItemDomainTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly Guid _bookingId = Guid.NewGuid();
    private readonly Guid _tourId = Guid.NewGuid();
    private readonly Guid _tourVariantId = Guid.NewGuid();

    private BookingItem VariantLine(int quantity = 2, decimal unitAmount = 450m) =>
        BookingItem.ForVariant(
            _bookingId,
            _tourId,
            "Camino Inca",
            _tourVariantId,
            "Privado · Adulto",
            quantity,
            LinePrice.Same(unitAmount, "PEN"),
            sortOrder: 0
        );

    [Fact]
    public void ForVariant_ComputesSubtotalFromPricePerPax()
    {
        var item = VariantLine();

        Assert.Equal(900m, item.Subtotal);
        Assert.Equal(_tourVariantId, item.TourVariantId);
        Assert.True(item.IsTourLine);
    }

    [Fact]
    public void ForVariant_FreezesTourAndLabel()
    {
        var item = VariantLine();

        Assert.Equal(_tourId, item.TourId);
        Assert.Equal("Camino Inca", item.TourName);
        Assert.Equal("Privado · Adulto", item.VariantLabel);
    }

    [Fact]
    public void ForVariant_WithConversion_FreezesRateAndDate()
    {
        var item = BookingItem.ForVariant(
            _bookingId,
            _tourId,
            "Camino Inca",
            _tourVariantId,
            "Adulto",
            1,
            new LinePrice(100m, "USD", 375m, 3.75m, Today),
            0
        );

        Assert.Equal(100m, item.OriginalAmount);
        Assert.Equal("USD", item.OriginalCurrency);
        Assert.Equal(375m, item.UnitAmount);
        Assert.Equal(3.75m, item.ExchangeRateUsed);
        Assert.Equal(Today, item.RateDate);
    }

    [Fact]
    public void ForVariant_SameCurrency_HasNoRate()
    {
        var item = VariantLine();

        Assert.Null(item.ExchangeRateUsed);
        Assert.Null(item.RateDate);
    }

    [Fact]
    public void ForVariant_WithZeroQuantity_ThrowsDomainException() =>
        Assert.Throws<DomainException>(() => VariantLine(quantity: 0));

    [Fact]
    public void ForVariant_WithEmptyBooking_ThrowsDomainException() =>
        Assert.Throws<DomainException>(() =>
            BookingItem.ForVariant(
                Guid.Empty,
                _tourId,
                "X",
                _tourVariantId,
                "X",
                1,
                LinePrice.Same(100m, "PEN"),
                0
            )
        );

    [Fact]
    public void ForVariant_WithEmptyTour_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            BookingItem.ForVariant(
                _bookingId,
                Guid.Empty,
                "X",
                _tourVariantId,
                "X",
                1,
                LinePrice.Same(100m, "PEN"),
                0
            )
        );
        Assert.Equal("El tour es obligatorio.", ex.Message);
    }

    [Fact]
    public void ForVariant_WithBlankTourName_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            BookingItem.ForVariant(
                _bookingId,
                _tourId,
                "  ",
                _tourVariantId,
                "X",
                1,
                LinePrice.Same(100m, "PEN"),
                0
            )
        );
        Assert.Equal("El nombre del tour es obligatorio.", ex.Message);
    }

    [Fact]
    public void ForVariant_WithInvalidCurrency_ThrowsDomainException() =>
        Assert.Throws<DomainException>(() =>
            BookingItem.ForVariant(
                _bookingId,
                _tourId,
                "X",
                _tourVariantId,
                "X",
                1,
                LinePrice.Same(100m, "SOLES"),
                0
            )
        );

    [Fact]
    public void LinePrice_WithNegativeRate_ThrowsDomainException() =>
        Assert.Throws<DomainException>(() =>
            BookingItem.ForVariant(
                _bookingId,
                _tourId,
                "X",
                _tourVariantId,
                "X",
                1,
                new LinePrice(100m, "USD", 375m, -1m, Today),
                0
            )
        );

    [Fact]
    public void LinePrice_RateWithoutDate_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            BookingItem.ForVariant(
                _bookingId,
                _tourId,
                "X",
                _tourVariantId,
                "X",
                1,
                new LinePrice(100m, "USD", 375m, 3.75m, null),
                0
            )
        );
        Assert.Equal("El tipo de cambio y su fecha van juntos.", ex.Message);
    }

    [Fact]
    public void UpdateQuantity_RecalculatesSubtotal_KeepingUnitAmountFrozen()
    {
        var item = VariantLine();

        item.UpdateQuantity(5);

        Assert.Equal(5, item.Quantity);
        Assert.Equal(450m, item.UnitAmount);
        Assert.Equal(2250m, item.Subtotal);
    }

    [Fact]
    public void UpdateQuantity_WithZero_ThrowsDomainException()
    {
        var item = VariantLine();

        Assert.Throws<DomainException>(() => item.UpdateQuantity(0));
    }

    [Fact]
    public void SetSortOrder_NegativeThrows()
    {
        var item = VariantLine();

        Assert.Throws<DomainException>(() => item.SetSortOrder(-1));
    }

    [Fact]
    public void NewItem_IsNotCustomized()
    {
        var item = VariantLine();

        Assert.False(item.IsCustomized);
        Assert.Null(item.CustomizationNotes);
    }

    [Fact]
    public void MarkCustomized_SetsFlagAndNote()
    {
        var item = VariantLine();

        item.MarkCustomized("sin tren a pedido del cliente");

        Assert.True(item.IsCustomized);
        Assert.Equal("sin tren a pedido del cliente", item.CustomizationNotes);
    }

    [Fact]
    public void MarkCustomized_Twice_AccumulatesNotes()
    {
        var item = VariantLine();

        item.MarkCustomized("x");
        item.MarkCustomized("y");

        Assert.True(item.IsCustomized);
        Assert.Equal("x | y", item.CustomizationNotes);
    }

    [Fact]
    public void UnmarkCustomized_ClearsFlagAndNotes()
    {
        var item = VariantLine();
        item.MarkCustomized("x");

        item.UnmarkCustomized();

        Assert.False(item.IsCustomized);
        Assert.Null(item.CustomizationNotes);
    }

    [Fact]
    public void SetTexts_UpdatesAndMarksCustomized()
    {
        var item = VariantLine();

        item.SetTexts("Cusco a mi manera", "Privado · Niño");

        Assert.Equal("Cusco a mi manera", item.TourName);
        Assert.Equal("Privado · Niño", item.VariantLabel);
        Assert.True(item.IsCustomized);
    }

    [Fact]
    public void SetTexts_Nulls_KeepValues()
    {
        var item = VariantLine();
        var name = item.TourName;

        item.SetTexts(null, null);

        Assert.Equal(name, item.TourName);
        Assert.False(item.IsCustomized);
    }

    [Fact]
    public void ApplyPriceAdjustment_PositiveDelta_IncreasesUnitAmountAndSubtotal()
    {
        var item = VariantLine(quantity: 2, unitAmount: 100m);

        item.ApplyPriceAdjustment(25m, "costo aumentado");

        Assert.Equal(125m, item.UnitAmount);
        Assert.Equal(250m, item.Subtotal);
        Assert.True(item.IsCustomized);
        Assert.Equal("costo aumentado", item.CustomizationNotes);
    }

    [Fact]
    public void ApplyPriceAdjustment_NegativeDelta_DecreasesUnitAmountAndSubtotal()
    {
        var item = VariantLine(quantity: 2, unitAmount: 100m);

        item.ApplyPriceAdjustment(-30m, "costo reducido");

        Assert.Equal(70m, item.UnitAmount);
        Assert.Equal(140m, item.Subtotal);
        Assert.True(item.IsCustomized);
    }

    [Fact]
    public void ResetToOriginalTariff_RestoresOriginalConvertedAmountAndClearsCustomization()
    {
        var item = BookingItem.ForVariant(
            _bookingId,
            _tourId,
            "Camino Inca",
            _tourVariantId,
            "Adulto",
            2,
            new LinePrice(100m, "USD", 375m, 3.75m, Today),
            0
        );

        item.ApplyPriceAdjustment(50m, "modificado");
        Assert.Equal(425m, item.UnitAmount);
        Assert.True(item.IsCustomized);

        item.ResetToOriginalTariff();

        Assert.Equal(375m, item.UnitAmount);
        Assert.Equal(750m, item.Subtotal);
        Assert.False(item.IsCustomized);
        Assert.Null(item.CustomizationNotes);
    }
}
