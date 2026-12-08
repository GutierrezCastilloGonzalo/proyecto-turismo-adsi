using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using People.Domain.Repositories;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Commands;

/// <summary>
/// Sin tour: los tours van en las líneas. Cliente por XOR (existente o in-situ).
/// Administradores pueden indicar `SellerId` explícito; si no lo indican, se usa su propio perfil de vendedor.
/// Asesores estándar siempre usan su perfil vinculado de sesión (se ignora `SellerId` ajeno).
/// `PaxCount` null = se asume 1 con aviso (compatibilidad). Name vacío = automático.
/// </summary>
public sealed record CreateBookingCommand(
    Guid? CustomerId,
    NewCustomerInput? NewCustomer,
    Guid? SellerId,
    Guid LanguageId,
    Guid CurrencyId,
    int? PaxCount,
    string? Name,
    DateOnly? TravelDate
) : IRequest<BookingResponse>;

public sealed class CreateBookingValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingValidator()
    {
        RuleFor(x => x)
            .Must(x => x.CustomerId.HasValue != (x.NewCustomer is not null))
            .WithMessage("Indica un cliente existente o los datos del nuevo, no ambos ni ninguno.");
        RuleFor(x => x.LanguageId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.PaxCount)
            .GreaterThan(0)
            .When(x => x.PaxCount.HasValue)
            .WithMessage("El PAX debe ser mayor a 0.");
        RuleFor(x => x.NewCustomer!.FullName)
            .NotEmpty()
            .MaximumLength(255)
            .When(x => x.NewCustomer is not null)
            .WithMessage("El nombre completo es obligatorio.");
        RuleFor(x => x.NewCustomer!.Email)
            .EmailAddress()
            .When(x => x.NewCustomer?.Email is not null)
            .WithMessage("El correo no es válido.");
        RuleFor(x => x.Name)
            .MaximumLength(Booking.NameMaxLength)
            .WithMessage(
                $"El nombre del paquete no puede superar {Booking.NameMaxLength} caracteres."
            );
        RuleFor(x => x.SellerId)
            .Must(s => !s.HasValue || s.Value != Guid.Empty)
            .WithMessage("El Id del asesor no puede ser vacío.");
    }
}

public sealed class CreateBookingHandler(
    IUnitOfWork uow,
    IValidator<CreateBookingCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    ICustomerRepository customers,
    ISellerRepository sellers,
    ILanguageRepository languages,
    ICurrencyRepository currencies,
    IPersonRepository persons,
    ICurrentUserContext currentUser,
    IDistributedSyncLock syncLock
) : CommandHandler<CreateBookingCommand, BookingResponse>(uow, validator)
{
    protected override async Task<BookingResponse> Execute(
        CreateBookingCommand request,
        CancellationToken ct
    )
    {
        var warnings = new List<BookingWarning>();

        var language = await languages.FindByIdAsync(request.LanguageId, ct);
        if (language is null)
            throw new NotFoundException($"Idioma con Id '{request.LanguageId}' no encontrado.");

        var currency = await currencies.FindByIdAsync(request.CurrencyId, ct);
        if (currency is null)
            throw new NotFoundException($"Moneda con Id '{request.CurrencyId}' no encontrada.");

        var seller = await ResolveSellerAsync(request.SellerId, ct);

        var customer = await BookingCustomerResolver.ResolveAsync(
            uow,
            persons,
            customers,
            request.CustomerId,
            request.NewCustomer,
            request.LanguageId,
            ct
        );

        var paxCount = request.PaxCount ?? 1;
        if (!request.PaxCount.HasValue)
            warnings.Add(
                new BookingWarning(
                    "PAX_DEFAULTED",
                    "No se indicó PAX: se asumió 1. Corrige la cabecera si viajan más."
                )
            );

        var code = await GenerateCodeAsync(ct);

        var entity = new Booking(
            code,
            customer.Id,
            seller.Id,
            request.LanguageId,
            currency.Code,
            paxCount,
            request.Name,
            request.TravelDate
        );
        bookings.Add(entity);

        return await BookingResponseComposer.ComposeAsync(
            entity,
            customer.Person?.DisplayName,
            seller.Person?.DisplayName,
            language.Name,
            bookingItems,
            ct,
            warnings
        );
    }

    private async Task<Seller> ResolveSellerAsync(Guid? explicitSellerId, CancellationToken ct)
    {
        var isAdmin = currentUser.Roles.Contains("Superadmin");

        if (isAdmin && explicitSellerId.HasValue)
        {
            var explicitSeller = await sellers.FindByIdAsync(explicitSellerId.Value, ct);
            if (explicitSeller is null || !explicitSeller.IsActive)
                throw new NotFoundException(
                    $"Asesor con Id '{explicitSellerId.Value}' no encontrado o inactivo."
                );

            return explicitSeller;
        }

        if (currentUser.AccountId is { } accountId)
        {
            var seller = await sellers.FindByAccountIdAsync(accountId, ct);
            if (seller is not null)
                return seller;
        }

        if (isAdmin)
        {
            throw new ConflictException(
                "Como administrador debes seleccionar un asesor para la reserva o vincular tu usuario a un perfil de asesor."
            );
        }

        throw new ConflictException(
            "Tu usuario no tiene un perfil de vendedor vinculado. "
                + "Pide a tu jefe que te vincule desde el módulo de vendedores."
        );
    }

    private async Task<string> GenerateCodeAsync(CancellationToken ct)
    {
        var year = DateTime.UtcNow.Year;

        // Advisory lock transaccional (mismo mecanismo que el sync de currencies/exchange-rates):
        // evita que dos altas simultáneas calculen el mismo siguiente número de secuencia.
        var acquired = await syncLock.TryAcquireAsync("booking-code-gen", ct);
        if (!acquired)
            throw new ConflictException(
                "Otra reserva se está generando en este momento, intenta de nuevo."
            );

        var count = await bookings.CountByYearAsync(year, ct);
        return $"BK-{year}-{(count + 1):D4}";
    }
}
