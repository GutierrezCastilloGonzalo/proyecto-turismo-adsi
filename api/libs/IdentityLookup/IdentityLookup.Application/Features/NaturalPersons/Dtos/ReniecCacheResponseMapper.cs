using IdentityLookup.Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace IdentityLookup.Application.Features.NaturalPersons;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class NaturalPersonResponseMapper
{
    public static partial ReniecCacheResponse ToResponse(this NaturalPersonCache entity);
}
