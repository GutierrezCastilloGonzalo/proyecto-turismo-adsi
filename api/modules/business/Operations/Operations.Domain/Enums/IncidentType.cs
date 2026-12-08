namespace Operations.Domain.Enums;

/// <summary>
/// Clasificación del imprevisto. El schema no la restringe con CHECK (es sólo un comentario con
/// valores de ejemplo), pero sigue siendo una clasificación cerrada — no un ciclo de vida — así
/// que va como enum real con conversión a string, no como el patrón string-const-array que
/// usaba la Central (eliminada: 10 estados operativos dados de baja en nov 2026).
/// </summary>
public enum IncidentType
{
    TransportDelay = 0,
    NoShow = 1,
    HotelComplaint = 2,
    Weather = 3,
    Other = 4,
}
