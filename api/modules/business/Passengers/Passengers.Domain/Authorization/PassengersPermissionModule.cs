using Auth.Domain.Authorization;

namespace Passengers.Domain.Authorization;

public sealed class PassengersPermissionModule : IPermissionModule
{
    private PassengersPermissionModule() { }

    public static string Id => "Passengers";
    public static string Label => "Pasajeros";
    public static string? Description =>
        "Ficha nominativa de quién viaja en cada línea de la reserva.";
    public static int Order => 55;
    public static string? IconKey => "users";
    public static string? RouteKey => "bookings";
}
