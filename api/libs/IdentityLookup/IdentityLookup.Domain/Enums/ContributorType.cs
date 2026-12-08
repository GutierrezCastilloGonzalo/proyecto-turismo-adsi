namespace IdentityLookup.Domain.Enums;

/// <summary>
/// Tipo de contribuyente SUNAT (Tabla 02).
/// Define la forma jurídica bajo la cual el contribuyente está constituido ante SUNAT.
/// Códigos oficiales (01-51) en ContributorTypeInfo.
/// Fuente: http://contenido.app.sunat.gob.pe/insc/RUC/TABLA+TIPO+DE+CONTRIBUYENTE.pdf
/// </summary>
public enum ContributorType
{
    // ── Personas naturales-like (RUC 10/15/17) ──
    NaturalPersonWithoutBusiness, // 01 — Persona Natural sin Negocio
    NaturalPersonWithBusiness, // 02 — Persona Natural con Negocio
    MaritalSocietyWithoutBusiness, // 03 — Sociedad Conyugal sin Negocio
    MaritalSocietyWithBusiness, // 04 — Sociedad Conyugal con Negocio
    UndividedSuccessionWithoutBusiness, // 05 — Sucesión Indivisa sin Negocio
    UndividedSuccessionWithBusiness, // 06 — Sucesión Indivisa con Negocio

    // ── Personas jurídicas (RUC 20) ──
    IndividualLimitedLiabilityCompany, // 07 — E.I.R.L.
    CivilSociety, // 08 — Sociedad Civil
    IrregularSociety, // 09 — Sociedad Irregular
    ParticipationAssociation, // 10 — Asociación en Participación
    Association, // 11 — Asociación
    Foundation, // 12 — Fundación
    SimpleLimitedPartnership, // 13 — Sociedad en Comandita Simple
    CollectiveCompany, // 14 — Sociedad Colectiva
    PublicInstitution, // 15 — Institución Pública
    ReligiousInstitution, // 16 — Institución Religiosa
    BenefitSociety, // 17 — Sociedad de Beneficencia
    MutualAidEntity, // 18 — Entidad de Auxilios Mutuos
    EducationalOrCulturalCenter, // 19 — Universidad, Centro Educativo y Cultural
    RegionalOrLocalGovernment, // 20 — Gobierno Regional o Local
    CentralGovernment, // 21 — Gobierno Central
    LaborCommunity, // 22 — Comunidad Laboral
    PeasantOrNativeCommunity, // 23 — Comunidad Campesina, Nativa y Comunal
    CooperativeOrAgriculturalSociety, // 24 — Cooperativa, Sociedad Agrícola
    SocialPropertyCompany, // 25 — Empresa de Propiedad Social
    AnonymousSociety, // 26 — Sociedad Anónima (S.A.)
    SharePartnershipCommandita, // 27 — Sociedad en Comandita por Acciones
    LimitedLiabilityCompany, // 28 — Sociedad Comercial de Responsabilidad Limitada (S.R.L.)
    ForeignBranchPermanentEstablishment, // 29 — Sucursal/Establecimiento Permanente de Empresa Extranjera
    PublicLawCompany, // 30 — Empresa de Derecho Público
    StatePrivateLawCompany, // 31 — Empresa Estatal de Derecho Privado
    MixedEconomyCompany, // 32 — Empresa de Economía Mixta
    StateShareholding, // 33 — Accionariado del Estado
    DiplomaticMissionOrInternationalOrg, // 34 — Misión Diplomática, Organismo Internacional
    HomeownersAssociation, // 35 — Junta de Propietarios
    NonDomiciledRepresentationOffice, // 36 — Oficina de Representación de No Domiciliado
    MutualInvestmentFund, // 37 — Fondo Mutuo de Inversión
    OpenAnonymousSociety, // 38 — Sociedad Anónima Abierta (S.A.A.)
    ClosedAnonymousSociety, // 39 — Sociedad Anónima Cerrada (S.A.C.)
    BusinessCollaborationContract, // 40 — Contrato de Colaboración Empresarial
    TechnicalCooperationInstitution, // 41 — Institución de Cooperación Técnica
    CommunityOfGoods, // 42 — Comunidad de Bienes
    MiningLimitedLiabilityCompany, // 43 — Sociedad Minera de Responsabilidad Limitada
    UnregisteredAssociationFoundationCommittee, // 44 — Asoc/Fund/Comité No Inscrito
    PoliticalParty, // 45 — Partido Político, Movimiento, Alianza
    DeFactoProfessionalAssociation, // 46 — Asociación de Hecho de Profesionales
    CafaeAndSubcafae, // 47 — CAFAE y Sub-CAFAE
    UnionOrFederation, // 48 — Sindicato, Federación
    ProfessionalCollege, // 49 — Colegio Profesional
    RegisteredCommittee, // 50 — Comité Inscrito
    GrassrootsSocialOrganization, // 51 — Organización Social de Base
}
