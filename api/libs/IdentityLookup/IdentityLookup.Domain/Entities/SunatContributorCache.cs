using IdentityLookup.Domain.Enums;
using IdentityLookup.Domain.ValueObjects;

namespace IdentityLookup.Domain.Entities;

/// <summary>
/// Cache de consultas por RUC a SUNAT.
/// Almacena el resultado para que consultas repetidas no golpeen la API externa.
/// Sirve tanto para RUC 10/15/17 (Persona Natural con/sin Negocio) como para RUC 20 (Persona Jurídica) —
/// SUNAT expone ambos en el mismo endpoint.
/// </summary>
public class SunatContributorCache : IdentityLookupEntity
{
    /// <summary>"Número de RUC" SUNAT.</summary>
    public string Ruc { get; private set; } = null!;

    /// <summary>"Apellidos y Nombres o Razón Social" SUNAT. Para RUC 10: apellidos + nombres. Para RUC 20: razón social.</summary>
    public string? BusinessName { get; private set; }

    /// <summary>"Nombre Comercial" SUNAT (marca bajo la que opera, puede diferir de la razón social).</summary>
    public string? TradeName { get; private set; }

    /// <summary>"Tipo Contribuyente" SUNAT (Tabla 02).</summary>
    public ContributorType? ContributorType { get; private set; }

    /// <summary>"Fecha de Inscripción" ante SUNAT.</summary>
    public DateOnly? RegistrationDate { get; private set; }

    /// <summary>"Fecha de Inicio de Actividades" ante SUNAT.</summary>
    public DateOnly? ActivityStartDate { get; private set; }

    /// <summary>"Estado del Contribuyente" SUNAT.</summary>
    public ContributorStatus? Status { get; private set; }

    /// <summary>"Condición del Contribuyente" SUNAT.</summary>
    public ContributorCondition? Condition { get; private set; }

    /// <summary>"Domicilio Fiscal" SUNAT (dirección abreviada).</summary>
    public string? Address { get; private set; }

    /// <summary>"Domicilio Fiscal" SUNAT completo con departamento/provincia/distrito.</summary>
    public string? FullAddress { get; private set; }

    public string? Department { get; private set; }
    public string? Province { get; private set; }
    public string? District { get; private set; }
    public string? UbigeoSunat { get; private set; }

    /// <summary>"Sistema Emisión de Comprobante" SUNAT.</summary>
    public CpeEmissionSystem? CpeEmissionSystem { get; private set; }

    /// <summary>"Sistema Contabilidad" SUNAT.</summary>
    public AccountingSystem? AccountingSystem { get; private set; }

    /// <summary>"Actividad(es) Económica(s)" SUNAT — lista CIIU (principal + secundarias).</summary>
    public List<EconomicActivity> EconomicActivities { get; private set; } = [];

    /// <summary>"Comprobantes de Pago c/aut. de impresión (F. 806 u 816)" SUNAT — lista de comprobantes físicos autorizados.</summary>
    public List<string> AuthorizedPrintedReceipts { get; private set; } = [];

    /// <summary>"Sistema de Emisión Electrónica" SUNAT — sistemas que el contribuyente tiene habilitados para emisión electrónica.</summary>
    public List<ElectronicEmissionInfo> ElectronicEmissionSystems { get; private set; } = [];

    /// <summary>"Emisor electrónico desde" SUNAT.</summary>
    public DateOnly? ElectronicEmitterSince { get; private set; }

    /// <summary>"Comprobantes Electrónicos" SUNAT — tipos de CPE que el contribuyente está facultado a emitir.</summary>
    public List<ElectronicReceiptInfo> ElectronicReceipts { get; private set; } = [];

    /// <summary>"Afiliado al PLE desde" SUNAT (Programa de Libros Electrónicos).</summary>
    public DateOnly? PleAffiliatedSince { get; private set; }

    /// <summary>"Padrones" SUNAT — lista de padrones a los que pertenece el contribuyente (ej. buenos contribuyentes, agentes de retención).</summary>
    public List<string> SunatPadrones { get; private set; } = [];

    // ── Flags preservados del modelo original ──
    public string? IsWithholdingAgent { get; private set; }
    public string? IsPerceptionAgent { get; private set; }
    public string? IsFuelPerceptionAgent { get; private set; }
    public string? IsGoodTaxpayer { get; private set; }

    /// <summary>Timestamp de la última sincronización exitosa con SUNAT.</summary>
    public DateTimeOffset? LastSunatSyncAt { get; private set; }

    public List<LegalRepresentativeCache> LegalRepresentatives { get; private set; } = [];

    public List<LegalEstablishmentCache> LegalEstablishments { get; private set; } = [];

    private SunatContributorCache() { }

    public SunatContributorCache(
        string ruc,
        string? businessName = null,
        string? tradeName = null,
        ContributorType? contributorType = null,
        DateOnly? registrationDate = null,
        DateOnly? activityStartDate = null,
        ContributorStatus? status = null,
        ContributorCondition? condition = null,
        string? address = null,
        string? fullAddress = null,
        string? department = null,
        string? province = null,
        string? district = null,
        string? ubigeoSunat = null,
        CpeEmissionSystem? cpeEmissionSystem = null,
        AccountingSystem? accountingSystem = null,
        List<EconomicActivity>? economicActivities = null,
        List<string>? authorizedPrintedReceipts = null,
        List<ElectronicEmissionInfo>? electronicEmissionSystems = null,
        DateOnly? electronicEmitterSince = null,
        List<ElectronicReceiptInfo>? electronicReceipts = null,
        DateOnly? pleAffiliatedSince = null,
        List<string>? sunatPadrones = null,
        string? isWithholdingAgent = null,
        string? isPerceptionAgent = null,
        string? isFuelPerceptionAgent = null,
        string? isGoodTaxpayer = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruc);

        Ruc = ruc.Trim();
        BusinessName = businessName?.Trim();
        TradeName = tradeName?.Trim();
        ContributorType = contributorType;
        RegistrationDate = registrationDate;
        ActivityStartDate = activityStartDate;
        Status = status;
        Condition = condition;
        Address = address?.Trim();
        FullAddress = fullAddress?.Trim();
        Department = department?.Trim();
        Province = province?.Trim();
        District = district?.Trim();
        UbigeoSunat = ubigeoSunat?.Trim();
        CpeEmissionSystem = cpeEmissionSystem;
        AccountingSystem = accountingSystem;
        EconomicActivities = economicActivities ?? [];
        AuthorizedPrintedReceipts = authorizedPrintedReceipts ?? [];
        ElectronicEmissionSystems = electronicEmissionSystems ?? [];
        ElectronicEmitterSince = electronicEmitterSince;
        ElectronicReceipts = electronicReceipts ?? [];
        PleAffiliatedSince = pleAffiliatedSince;
        SunatPadrones = sunatPadrones ?? [];
        IsWithholdingAgent = isWithholdingAgent?.Trim();
        IsPerceptionAgent = isPerceptionAgent?.Trim();
        IsFuelPerceptionAgent = isFuelPerceptionAgent?.Trim();
        IsGoodTaxpayer = isGoodTaxpayer?.Trim();
        LastSunatSyncAt = DateTimeOffset.UtcNow;
    }

    public void AddRepresentative(LegalRepresentativeCache representative)
    {
        LegalRepresentatives.Add(representative);
    }

    public void AddRepresentatives(IEnumerable<LegalRepresentativeCache> representatives)
    {
        LegalRepresentatives.AddRange(representatives);
    }

    /// <summary>
    /// Marca la entidad como recién sincronizada con SUNAT.
    /// </summary>
    public void MarkSynced()
    {
        LastSunatSyncAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Merge field-by-field desde un cache fresco (recién traído de SUNAT). Solo pisa los
    /// campos cuyo valor fresco es no-vacío — si la fuente externa devuelve vacío para un
    /// campo (p.ej. el scrape no parseó esa sección), se preserva el valor cacheado.
    /// Listas no-vacías reemplazan, listas vacías preservan. Siempre actualiza
    /// <see cref="LastSunatSyncAt"/>.
    /// </summary>
    public void MergeFromFresh(SunatContributorCache fresh)
    {
        if (!string.IsNullOrWhiteSpace(fresh.BusinessName))
            BusinessName = fresh.BusinessName.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.TradeName))
            TradeName = fresh.TradeName.Trim();
        if (fresh.ContributorType is not null)
            ContributorType = fresh.ContributorType;
        if (fresh.RegistrationDate is not null)
            RegistrationDate = fresh.RegistrationDate;
        if (fresh.ActivityStartDate is not null)
            ActivityStartDate = fresh.ActivityStartDate;
        if (fresh.Status is not null)
            Status = fresh.Status;
        if (fresh.Condition is not null)
            Condition = fresh.Condition;
        if (!string.IsNullOrWhiteSpace(fresh.Address))
            Address = fresh.Address.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.FullAddress))
            FullAddress = fresh.FullAddress.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.Department))
            Department = fresh.Department.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.Province))
            Province = fresh.Province.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.District))
            District = fresh.District.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.UbigeoSunat))
            UbigeoSunat = fresh.UbigeoSunat.Trim();
        if (fresh.CpeEmissionSystem is not null)
            CpeEmissionSystem = fresh.CpeEmissionSystem;
        if (fresh.AccountingSystem is not null)
            AccountingSystem = fresh.AccountingSystem;
        if (fresh.EconomicActivities.Count > 0)
            EconomicActivities = [.. fresh.EconomicActivities];
        if (fresh.AuthorizedPrintedReceipts.Count > 0)
            AuthorizedPrintedReceipts = [.. fresh.AuthorizedPrintedReceipts];
        if (fresh.ElectronicEmissionSystems.Count > 0)
            ElectronicEmissionSystems = [.. fresh.ElectronicEmissionSystems];
        if (fresh.ElectronicEmitterSince is not null)
            ElectronicEmitterSince = fresh.ElectronicEmitterSince;
        if (fresh.ElectronicReceipts.Count > 0)
            ElectronicReceipts = [.. fresh.ElectronicReceipts];
        if (fresh.PleAffiliatedSince is not null)
            PleAffiliatedSince = fresh.PleAffiliatedSince;
        if (fresh.SunatPadrones.Count > 0)
            SunatPadrones = [.. fresh.SunatPadrones];
        if (!string.IsNullOrWhiteSpace(fresh.IsWithholdingAgent))
            IsWithholdingAgent = fresh.IsWithholdingAgent.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.IsPerceptionAgent))
            IsPerceptionAgent = fresh.IsPerceptionAgent.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.IsFuelPerceptionAgent))
            IsFuelPerceptionAgent = fresh.IsFuelPerceptionAgent.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.IsGoodTaxpayer))
            IsGoodTaxpayer = fresh.IsGoodTaxpayer.Trim();
        // LegalRepresentatives NO se mergea acá — los items del fresh vienen del scraper con
        // FK = Guid.Empty y no se pueden adjuntar directo a la nav de un parent trackeado
        // (EF Core entra en estado inconsistente y SaveChanges lanza DbUpdateConcurrencyException).
        // Los handlers que llaman a MergeFromFresh manejan los reps explícitamente vía
        // ILegalRepresentativeCacheRepository: Remove(viejos) + Add(clones con FK = this.Id).
        LastSunatSyncAt = DateTimeOffset.UtcNow;
    }
}
