using Billing.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Billing.UnitTests.Domain;

public sealed class PaymentHolderTests
{
    private static readonly Guid BookingId = Guid.NewGuid();

    [Fact]
    public void Create_TrimsTheNameAndKeepsTheAssignedAmount()
    {
        var holder = new PaymentHolder(BookingId, "  Juan Pérez  ", 1200m);

        Assert.Equal("Juan Pérez", holder.FullName);
        Assert.Equal(1200m, holder.AssignedAmount);
        Assert.True(holder.IsActive);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Throws_WhenAssignedAmountIsNotPositive(decimal amount) =>
        Assert.Throws<DomainException>(() => new PaymentHolder(BookingId, "Juan", amount));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Throws_WhenNameIsBlank(string name) =>
        Assert.Throws<DomainException>(() => new PaymentHolder(BookingId, name, 100m));

    [Fact]
    public void Create_Throws_WithoutBooking() =>
        Assert.Throws<DomainException>(() => new PaymentHolder(Guid.Empty, "Juan", 100m));

    [Fact]
    public void Update_ChangesNameAndAmount()
    {
        var holder = new PaymentHolder(BookingId, "Juan", 1000m);

        holder.Update("Juan Pérez", 1500m);

        Assert.Equal("Juan Pérez", holder.FullName);
        Assert.Equal(1500m, holder.AssignedAmount);
    }

    [Fact]
    public void Deactivate_And_Activate_ToggleTheFlag()
    {
        var holder = new PaymentHolder(BookingId, "Juan", 100m);

        holder.Deactivate();
        Assert.False(holder.IsActive);

        holder.Activate();
        Assert.True(holder.IsActive);
    }
}
