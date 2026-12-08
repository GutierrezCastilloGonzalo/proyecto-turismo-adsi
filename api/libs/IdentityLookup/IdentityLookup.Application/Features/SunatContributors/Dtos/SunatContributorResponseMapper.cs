using IdentityLookup.Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace IdentityLookup.Application.Features.SunatContributors;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class SunatContributorResponseMapper
{
    public static partial SunatContributorResponse ToResponse(this SunatContributorCache entity);

    private static partial SunatLegalRepresentativeSnapshot ToRepResponse(
        this LegalRepresentativeCache representative
    );
}
