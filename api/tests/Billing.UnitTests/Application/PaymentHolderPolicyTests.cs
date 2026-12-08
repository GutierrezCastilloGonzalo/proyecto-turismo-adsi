using Billing.Application.PaymentHolders;
using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using Sales.Domain.Entities;
using Setup.Domain.Exceptions;
using Setup.Domain.Pagination;

namespace Billing.UnitTests.Application;

public sealed class PaymentHolderPolicyTests
{
    private readonly FakePaymentHolderRepository _holders = new();
    private readonly Booking _booking;

    public PaymentHolderPolicyTests()
    {
        _booking = new Booking(
            "RES-0001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "USD",
            2,
            travelDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
        );
        _booking.RecalculateTotal(1000m);
    }

    private Task Check(decimal assignedAmount, Guid? excludeHolderId = null) =>
        PaymentHolderPolicy.EnsureAssignmentFitsAsync(
            _holders,
            _booking,
            assignedAmount,
            excludeHolderId,
            CancellationToken.None
        );

    private PaymentHolder Seed(decimal assignedAmount)
    {
        var holder = new PaymentHolder(_booking.Id, "Titular", assignedAmount);
        _holders.Items.Add(holder);
        return holder;
    }

    [Fact]
    public async Task Fits_WhenNothingIsAssignedYet() => await Check(1000m);

    [Fact]
    public async Task Fits_WhenTheSplitAddsUpExactly()
    {
        Seed(600m);

        await Check(400m);
    }

    [Fact]
    public async Task Throws_WhenTheSplitExceedsTheBookingTotal()
    {
        Seed(600m);

        await Assert.ThrowsAsync<ConflictException>(() => Check(500m));
    }

    /// <summary>
    /// Al editar un titular hay que descontarlo del total ya repartido; si no, su propio monto se
    /// cuenta dos veces y subirlo aunque sea un centavo sería imposible.
    /// </summary>
    [Fact]
    public async Task Fits_WhenRaisingTheOnlyHolderToTheFullTotal()
    {
        var holder = Seed(600m);

        await Check(1000m, excludeHolderId: holder.Id);
    }

    [Fact]
    public async Task Throws_WhenRaisingAHolderPastWhatIsLeft()
    {
        var first = Seed(600m);
        Seed(300m);

        // Quedan 700 disponibles para el primero (1000 - 300 del segundo).
        await Assert.ThrowsAsync<ConflictException>(() => Check(701m, excludeHolderId: first.Id));
    }

    /// <summary>Los archivados no ocupan cupo: dejaron de ser una cuenta por cobrar.</summary>
    [Fact]
    public async Task ArchivedHolders_DoNotConsumeTheTotal()
    {
        var archived = Seed(600m);
        archived.Deactivate();

        await Check(1000m);
    }
}

internal sealed class FakePaymentHolderRepository : IPaymentHolderRepository
{
    public List<PaymentHolder> Items { get; } = [];

    public IQueryable<PaymentHolder> Query() => Items.AsQueryable();

    public void Add(PaymentHolder entity) => Items.Add(entity);

    public void Remove(PaymentHolder entity) => Items.Remove(entity);

    public Task<PaymentHolder?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.Id == id && x.IsActive));

    public Task<PaymentHolder?> FindByIdUnfilteredAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

    public Task<IReadOnlyList<PaymentHolder>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<PaymentHolder>>([
            .. Items.Where(x => x.BookingId == bookingId),
        ]);

    public Task<decimal> SumAssignedAmountAsync(
        Guid bookingId,
        Guid? excludeHolderId = null,
        CancellationToken ct = default
    ) =>
        Task.FromResult(
            Items
                .Where(x =>
                    x.IsActive
                    && x.BookingId == bookingId
                    && (excludeHolderId == null || x.Id != excludeHolderId)
                )
                .Sum(x => x.AssignedAmount)
        );

    /// <summary>
    /// Sin implementar a propósito: la consulta de cuentas por cobrar agrega en SQL, así que un
    /// doble en memoria la daría por buena sin probar nada. Se cubre en los tests de integración.
    /// </summary>
    public Task<(IReadOnlyList<BookingReceivable> Items, int Total)> SearchReceivablesAsync(
        string? search,
        bool onlyWithBalance,
        int page,
        int pageSize,
        CancellationToken ct = default
    ) => throw new NotImplementedException();

    public Task<List<TResult>> FindManyAsync<TResult>(
        FilterRequest request,
        Func<PaymentHolder, TResult> mapper,
        Func<IQueryable<PaymentHolder>, IQueryable<PaymentHolder>>? filter = null,
        CancellationToken ct = default
    ) => throw new NotImplementedException();

    public Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
        PagedRequest request,
        Func<PaymentHolder, TResult> mapper,
        Func<IQueryable<PaymentHolder>, IQueryable<PaymentHolder>>? filter = null,
        CancellationToken ct = default
    ) => throw new NotImplementedException();
}
