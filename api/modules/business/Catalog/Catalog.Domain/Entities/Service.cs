using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Servicios atómicos reutilizables (entradas, guiados, traslados, alimentación, hospedaje).
/// Tabla casi estructural: el nombre NO es columna, vive en i18n.entity_translations
/// (entity_type = 'Service', field = 'name'), en todos los idiomas incluido el español.
/// La única columna propia es <see cref="ServiceType"/>: el discriminador que declara qué
/// unidades comerciales acepta el servicio (ver <c>BillingRules</c>).
/// </summary>
public sealed class Service : AggregateRoot
{
    /// <summary>Tipos de servicio. OTHER acepta todas las unidades (ver BillingRules).</summary>
    public static class ServiceTypes
    {
        public const string Transport = "TRANSPORT";
        public const string Ticket = "TICKET";
        public const string Guide = "GUIDE";
        public const string Meal = "MEAL";
        public const string Lodging = "LODGING";
        public const string Other = "OTHER";
    }

    private static readonly string[] ValidServiceTypes =
    [
        ServiceTypes.Transport,
        ServiceTypes.Ticket,
        ServiceTypes.Guide,
        ServiceTypes.Meal,
        ServiceTypes.Lodging,
        ServiceTypes.Other,
    ];

    /// <summary>Discriminador del átomo. Default OTHER al crear (se tipa después).</summary>
    public string ServiceType { get; private set; } = ServiceTypes.Other;

    /// <summary>Constructor de EF. El de negocio es <see cref="Create"/>.</summary>
    private Service() { }

    /// <summary>
    /// Factory en vez de constructor público: sin parámetros de negocio, la firma pública
    /// colisionaría con la privada que necesita EF.
    /// </summary>
    public static Service Create() =>
        new()
        {
            ServiceType = ServiceTypes.Other,
            IsActive = true,
            // Obligatorio: ningún interceptor sella CreatedAt (UpdatedAtStampInterceptor sólo
            // toca UpdatedAt en Modified). Sin esto queda en 0001-01-01 → -infinity en Postgres,
            // y rompe el orden por defecto del repositorio y los filtros DateFrom/DateTo.
            CreatedAt = DateTimeOffset.UtcNow,
        };

    /// <summary>Tipa el servicio (transporte, boleto, guía, comida, hospedaje u otro).</summary>
    public void SetServiceType(string serviceType)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(serviceType),
            "El tipo de servicio es obligatorio."
        );
        var normalized = serviceType.Trim();
        DomainException.ThrowIf(
            !ValidServiceTypes.Contains(normalized),
            "El tipo de servicio no es válido."
        );
        ServiceType = normalized;
        TouchUpdatedAt();
    }

    /// <summary>Marca UpdatedAt cuando sólo cambió el texto, que vive fuera de esta tabla.</summary>
    public void Touch() => TouchUpdatedAt();

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
