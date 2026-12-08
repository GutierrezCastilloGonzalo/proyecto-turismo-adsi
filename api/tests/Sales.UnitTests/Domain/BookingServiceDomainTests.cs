using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.UnitTests.Domain;

public sealed class BookingServiceDomainTests
{
    private readonly Guid _bookingId = Guid.NewGuid();
    private readonly Guid _itemId = Guid.NewGuid();
    private readonly Guid _serviceId = Guid.NewGuid();

    [Fact]
    public void ForTour_copies_template_data_and_is_not_edited()
    {
        var svc = BookingService.ForTour(
            _bookingId,
            _itemId,
            _serviceId,
            "Transporte turístico",
            true,
            1
        );

        Assert.Equal(_bookingId, svc.BookingId);
        Assert.Equal(_itemId, svc.BookingItemId);
        Assert.Equal(_serviceId, svc.ServiceId);
        Assert.Equal("Transporte turístico", svc.ServiceName);
        Assert.True(svc.IsIncluded);
        Assert.Equal(1, svc.SortOrder);
        Assert.False(svc.IsEdited);
        Assert.True(svc.IsActive);
    }

    [Fact]
    public void Manual_service_is_marked_edited()
    {
        var svc = BookingService.Manual(
            _bookingId,
            "Almuerzo buffet",
            false,
            2,
            "Opción vegetariana"
        );

        Assert.Equal(_bookingId, svc.BookingId);
        Assert.Null(svc.BookingItemId);
        Assert.Null(svc.ServiceId);
        Assert.Equal("Almuerzo buffet", svc.ServiceName);
        Assert.False(svc.IsIncluded);
        Assert.Equal("Opción vegetariana", svc.Notes);
        Assert.True(svc.IsEdited);
    }

    [Fact]
    public void Update_changes_data_and_marks_edited()
    {
        var svc = BookingService.ForTour(_bookingId, _itemId, _serviceId, "Guía oficial", true, 1);
        svc.Update("Guía bilingüe privado", true, "Inglés/Español");

        Assert.Equal("Guía bilingüe privado", svc.ServiceName);
        Assert.True(svc.IsIncluded);
        Assert.Equal("Inglés/Español", svc.Notes);
        Assert.True(svc.IsEdited);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ServiceName_is_required(string name)
    {
        var ex = Assert.Throws<DomainException>(() =>
            BookingService.ForTour(_bookingId, _itemId, _serviceId, name, true, 1)
        );
        Assert.Equal("El nombre del servicio es obligatorio.", ex.Message);
    }
}
