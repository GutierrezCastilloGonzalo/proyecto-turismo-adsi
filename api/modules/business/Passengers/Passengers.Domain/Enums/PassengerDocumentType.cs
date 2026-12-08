namespace Passengers.Domain.Enums;

/// <summary>
/// Tipo de documento de viaje guardado en la bóveda del pasajero. Distinto del
/// <see cref="Entities.Passenger.DocumentType"/> de texto libre: acá clasifica el archivo subido,
/// no el documento de identidad con el que se emitió el boleto.
/// </summary>
public enum PassengerDocumentType
{
    Passport = 0,
    Dni = 1,
    StudentCard = 2,
    Insurance = 3,
    MinorAuthorization = 4,
    Other = 5,
}
