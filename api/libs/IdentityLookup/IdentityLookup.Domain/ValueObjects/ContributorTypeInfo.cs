using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Value object for ContributorType enum.
/// Code matches SUNAT Tabla 02 — Tipo de Contribuyente (two-digit string).
/// Category derives whether the contributor is a natural-person-like entity (RUC 10/15/17)
/// or a legal-entity-like entity (RUC 20).
/// Fuente: http://contenido.app.sunat.gob.pe/insc/RUC/TABLA+TIPO+DE+CONTRIBUYENTE.pdf
/// </summary>
public record ContributorTypeInfo : IEnumValueObject<ContributorType>
{
    public required ContributorType Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }
    public required ContributorCategory Category { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private ContributorTypeInfo(
        ContributorType value,
        WordForms label,
        string code,
        ContributorCategory category
    )
    {
        Value = value;
        Label = label;
        Code = code;
        Category = category;
    }

    private static readonly Dictionary<ContributorType, ContributorTypeInfo> Items = new()
    {
        // ── NaturalPerson-like (RUC 10/15/17) ──
        [ContributorType.NaturalPersonWithoutBusiness] = new(
            ContributorType.NaturalPersonWithoutBusiness,
            new WordForms("Persona Natural sin Negocio"),
            "01",
            ContributorCategory.NaturalPerson
        ),
        [ContributorType.NaturalPersonWithBusiness] = new(
            ContributorType.NaturalPersonWithBusiness,
            new WordForms("Persona Natural con Negocio"),
            "02",
            ContributorCategory.NaturalPerson
        ),
        [ContributorType.MaritalSocietyWithoutBusiness] = new(
            ContributorType.MaritalSocietyWithoutBusiness,
            new WordForms("Sociedad Conyugal sin Negocio"),
            "03",
            ContributorCategory.NaturalPerson
        ),
        [ContributorType.MaritalSocietyWithBusiness] = new(
            ContributorType.MaritalSocietyWithBusiness,
            new WordForms("Sociedad Conyugal con Negocio"),
            "04",
            ContributorCategory.NaturalPerson
        ),
        [ContributorType.UndividedSuccessionWithoutBusiness] = new(
            ContributorType.UndividedSuccessionWithoutBusiness,
            new WordForms("Sucesión Indivisa sin Negocio"),
            "05",
            ContributorCategory.NaturalPerson
        ),
        [ContributorType.UndividedSuccessionWithBusiness] = new(
            ContributorType.UndividedSuccessionWithBusiness,
            new WordForms("Sucesión Indivisa con Negocio"),
            "06",
            ContributorCategory.NaturalPerson
        ),

        // ── LegalEntity (RUC 20) ──
        [ContributorType.IndividualLimitedLiabilityCompany] = new(
            ContributorType.IndividualLimitedLiabilityCompany,
            new WordForms("Empresa Individual de Responsabilidad Limitada")
            {
                Abbreviation = "E.I.R.L.",
            },
            "07",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.CivilSociety] = new(
            ContributorType.CivilSociety,
            new WordForms("Sociedad Civil"),
            "08",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.IrregularSociety] = new(
            ContributorType.IrregularSociety,
            new WordForms("Sociedad Irregular"),
            "09",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.ParticipationAssociation] = new(
            ContributorType.ParticipationAssociation,
            new WordForms("Asociación en Participación"),
            "10",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.Association] = new(
            ContributorType.Association,
            new WordForms("Asociación"),
            "11",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.Foundation] = new(
            ContributorType.Foundation,
            new WordForms("Fundación"),
            "12",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.SimpleLimitedPartnership] = new(
            ContributorType.SimpleLimitedPartnership,
            new WordForms("Sociedad en Comandita Simple"),
            "13",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.CollectiveCompany] = new(
            ContributorType.CollectiveCompany,
            new WordForms("Sociedad Colectiva"),
            "14",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.PublicInstitution] = new(
            ContributorType.PublicInstitution,
            new WordForms("Institución Pública"),
            "15",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.ReligiousInstitution] = new(
            ContributorType.ReligiousInstitution,
            new WordForms("Institución Religiosa"),
            "16",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.BenefitSociety] = new(
            ContributorType.BenefitSociety,
            new WordForms("Sociedad de Beneficencia"),
            "17",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.MutualAidEntity] = new(
            ContributorType.MutualAidEntity,
            new WordForms("Entidad de Auxilios Mutuos"),
            "18",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.EducationalOrCulturalCenter] = new(
            ContributorType.EducationalOrCulturalCenter,
            new WordForms("Universidad, Centro Educativo y Cultural"),
            "19",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.RegionalOrLocalGovernment] = new(
            ContributorType.RegionalOrLocalGovernment,
            new WordForms("Gobierno Regional o Local"),
            "20",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.CentralGovernment] = new(
            ContributorType.CentralGovernment,
            new WordForms("Gobierno Central"),
            "21",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.LaborCommunity] = new(
            ContributorType.LaborCommunity,
            new WordForms("Comunidad Laboral"),
            "22",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.PeasantOrNativeCommunity] = new(
            ContributorType.PeasantOrNativeCommunity,
            new WordForms("Comunidad Campesina, Nativa y Comunal"),
            "23",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.CooperativeOrAgriculturalSociety] = new(
            ContributorType.CooperativeOrAgriculturalSociety,
            new WordForms("Cooperativa, Sociedad Agrícola"),
            "24",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.SocialPropertyCompany] = new(
            ContributorType.SocialPropertyCompany,
            new WordForms("Empresa de Propiedad Social"),
            "25",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.AnonymousSociety] = new(
            ContributorType.AnonymousSociety,
            new WordForms("Sociedad Anónima") { Abbreviation = "S.A." },
            "26",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.SharePartnershipCommandita] = new(
            ContributorType.SharePartnershipCommandita,
            new WordForms("Sociedad en Comandita por Acciones"),
            "27",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.LimitedLiabilityCompany] = new(
            ContributorType.LimitedLiabilityCompany,
            new WordForms("Sociedad Comercial de Responsabilidad Limitada")
            {
                Abbreviation = "S.R.L.",
            },
            "28",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.ForeignBranchPermanentEstablishment] = new(
            ContributorType.ForeignBranchPermanentEstablishment,
            new WordForms("Sucursal o Establecimiento Permanente de Empresa Extranjera"),
            "29",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.PublicLawCompany] = new(
            ContributorType.PublicLawCompany,
            new WordForms("Empresa de Derecho Público"),
            "30",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.StatePrivateLawCompany] = new(
            ContributorType.StatePrivateLawCompany,
            new WordForms("Empresa Estatal de Derecho Privado"),
            "31",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.MixedEconomyCompany] = new(
            ContributorType.MixedEconomyCompany,
            new WordForms("Empresa de Economía Mixta"),
            "32",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.StateShareholding] = new(
            ContributorType.StateShareholding,
            new WordForms("Accionariado del Estado"),
            "33",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.DiplomaticMissionOrInternationalOrg] = new(
            ContributorType.DiplomaticMissionOrInternationalOrg,
            new WordForms("Misión Diplomática u Organismo Internacional"),
            "34",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.HomeownersAssociation] = new(
            ContributorType.HomeownersAssociation,
            new WordForms("Junta de Propietarios"),
            "35",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.NonDomiciledRepresentationOffice] = new(
            ContributorType.NonDomiciledRepresentationOffice,
            new WordForms("Oficina de Representación de No Domiciliado"),
            "36",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.MutualInvestmentFund] = new(
            ContributorType.MutualInvestmentFund,
            new WordForms("Fondo Mutuo de Inversión"),
            "37",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.OpenAnonymousSociety] = new(
            ContributorType.OpenAnonymousSociety,
            new WordForms("Sociedad Anónima Abierta") { Abbreviation = "S.A.A." },
            "38",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.ClosedAnonymousSociety] = new(
            ContributorType.ClosedAnonymousSociety,
            new WordForms("Sociedad Anónima Cerrada") { Abbreviation = "S.A.C." },
            "39",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.BusinessCollaborationContract] = new(
            ContributorType.BusinessCollaborationContract,
            new WordForms("Contrato de Colaboración Empresarial"),
            "40",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.TechnicalCooperationInstitution] = new(
            ContributorType.TechnicalCooperationInstitution,
            new WordForms("Institución de Cooperación Técnica"),
            "41",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.CommunityOfGoods] = new(
            ContributorType.CommunityOfGoods,
            new WordForms("Comunidad de Bienes"),
            "42",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.MiningLimitedLiabilityCompany] = new(
            ContributorType.MiningLimitedLiabilityCompany,
            new WordForms("Sociedad Minera de Responsabilidad Limitada"),
            "43",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.UnregisteredAssociationFoundationCommittee] = new(
            ContributorType.UnregisteredAssociationFoundationCommittee,
            new WordForms("Asociación, Fundación o Comité No Inscrito"),
            "44",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.PoliticalParty] = new(
            ContributorType.PoliticalParty,
            new WordForms("Partido Político, Movimiento o Alianza"),
            "45",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.DeFactoProfessionalAssociation] = new(
            ContributorType.DeFactoProfessionalAssociation,
            new WordForms("Asociación de Hecho de Profesionales"),
            "46",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.CafaeAndSubcafae] = new(
            ContributorType.CafaeAndSubcafae,
            new WordForms("CAFAE y Sub-CAFAE"),
            "47",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.UnionOrFederation] = new(
            ContributorType.UnionOrFederation,
            new WordForms("Sindicato o Federación"),
            "48",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.ProfessionalCollege] = new(
            ContributorType.ProfessionalCollege,
            new WordForms("Colegio Profesional"),
            "49",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.RegisteredCommittee] = new(
            ContributorType.RegisteredCommittee,
            new WordForms("Comité Inscrito"),
            "50",
            ContributorCategory.LegalEntity
        ),
        [ContributorType.GrassrootsSocialOrganization] = new(
            ContributorType.GrassrootsSocialOrganization,
            new WordForms("Organización Social de Base"),
            "51",
            ContributorCategory.LegalEntity
        ),
    };

    public static ContributorTypeInfo From(ContributorType value) => Items[value];

    public static IReadOnlyCollection<ContributorTypeInfo> All => Items.Values;
}
