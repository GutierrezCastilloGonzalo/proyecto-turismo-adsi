namespace Sales.Application.Bookings.Dtos;

/// <summary>Cliente creado in-situ: persona natural con lo mínimo para vender ya.</summary>
public sealed record NewCustomerInput(string FullName, string? Email = null, string? Phone = null);

/// <summary>
/// El paquete no lleva tour: los tours van en las líneas. <c>Name</c> vacío = se arma con los
/// tours cotizados; <c>TravelDate</c> es tentativa y puede faltar mientras es cotización.
/// Cliente por XOR: <c>CustomerId</c> existente o <c>NewCustomer</c> in-situ. <c>SellerId</c> se
/// mantiene por compatibilidad pero se ignora: el vendedor siempre es el logueado.
/// <c>PaxCount</c> null = se asume 1 con aviso (compatibilidad con clientes viejos).
/// </summary>
public sealed record CreateBookingRequest(
    Guid? CustomerId,
    NewCustomerInput? NewCustomer,
    Guid? SellerId,
    Guid LanguageId,
    Guid CurrencyId,
    int? PaxCount,
    string? Name = null,
    DateOnly? TravelDate = null
);

/// <summary>
/// <c>Name</c> vacío vuelve al nombre automático. Sin vendedor: se fija al crear.
/// <c>SellerId</c> se mantiene por compatibilidad pero se ignora.
/// Cliente por XOR igual que al crear.
/// </summary>
public sealed record UpdateBookingRequest(
    Guid? CustomerId,
    NewCustomerInput? NewCustomer,
    Guid? SellerId,
    Guid LanguageId,
    Guid CurrencyId,
    int? PaxCount,
    string? Name = null,
    DateOnly? TravelDate = null
);

/// <summary>Reversión tediosa: motivo de catálogo + detalle + código tipeado, todo obligatorio.</summary>
public sealed record ReverseBookingRequest(Guid ReasonId, string Detail, string ExpectedCode);
