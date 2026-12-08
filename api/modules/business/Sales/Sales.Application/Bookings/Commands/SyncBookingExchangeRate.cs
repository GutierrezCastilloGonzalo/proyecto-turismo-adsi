using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Sync.Commands;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Application.Variants.Commands;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Commands;

public sealed record PreviewBookingExchangeRateSyncCommand(
    Guid BookingId,
    string BaseCurrencyCode,
    string TargetCurrencyCode
) : IRequest<ExchangeRateSyncPreviewResponse>;

public sealed record ApplyBookingExchangeRateSyncCommand(
    Guid BookingId,
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    DateOnly Date,
    string ExpectedFingerprint
) : IRequest<ExchangeRateSyncPreviewResponse>;

public sealed class PreviewBookingExchangeRateSyncCommandValidator
    : AbstractValidator<PreviewBookingExchangeRateSyncCommand>
{
    public PreviewBookingExchangeRateSyncCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.BaseCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.TargetCurrencyCode).NotEmpty().Length(3);
    }
}

public sealed class ApplyBookingExchangeRateSyncCommandValidator
    : AbstractValidator<ApplyBookingExchangeRateSyncCommand>
{
    public ApplyBookingExchangeRateSyncCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.BaseCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.TargetCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.ExpectedFingerprint).NotEmpty();
    }
}

internal static class BookingSyncPair
{
    public static async Task EnsureValidBookingPairAsync(
        Guid bookingId,
        string baseCurrencyCode,
        string targetCurrencyCode,
        IBookingRepository bookings,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(bookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{bookingId}' no encontrada.");

        if (string.Equals(baseCurrencyCode, targetCurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("La moneda de origen y la de destino deben ser distintas.");
    }
}

public sealed class PreviewBookingExchangeRateSyncCommandHandler(
    IBookingRepository bookings,
    ISender sender,
    IValidator<PreviewBookingExchangeRateSyncCommand> validator
) : IRequestHandler<PreviewBookingExchangeRateSyncCommand, ExchangeRateSyncPreviewResponse>
{
    public async Task<ExchangeRateSyncPreviewResponse> Handle(
        PreviewBookingExchangeRateSyncCommand request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await BookingSyncPair.EnsureValidBookingPairAsync(
            request.BookingId,
            request.BaseCurrencyCode,
            request.TargetCurrencyCode,
            bookings,
            ct
        );

        var today = TourTariffSyncPair.Today();
        return await sender.Send(
            new PreviewExchangeRateSyncCommand(
                request.BaseCurrencyCode.ToUpperInvariant(),
                request.TargetCurrencyCode.ToUpperInvariant(),
                today,
                today
            ),
            ct
        );
    }
}

public sealed class ApplyBookingExchangeRateSyncCommandHandler(
    IBookingRepository bookings,
    ISender sender,
    IValidator<ApplyBookingExchangeRateSyncCommand> validator
) : IRequestHandler<ApplyBookingExchangeRateSyncCommand, ExchangeRateSyncPreviewResponse>
{
    public async Task<ExchangeRateSyncPreviewResponse> Handle(
        ApplyBookingExchangeRateSyncCommand request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await BookingSyncPair.EnsureValidBookingPairAsync(
            request.BookingId,
            request.BaseCurrencyCode,
            request.TargetCurrencyCode,
            bookings,
            ct
        );

        return await sender.Send(
            new ApplyExchangeRateSyncCommand(
                request.Date,
                request.Date,
                request.ExpectedFingerprint,
                request.BaseCurrencyCode.ToUpperInvariant(),
                request.TargetCurrencyCode.ToUpperInvariant()
            ),
            ct
        );
    }
}
