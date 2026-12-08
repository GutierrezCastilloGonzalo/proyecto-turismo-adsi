using Auth.Application.Accounts;
using Auth.Application.Dtos;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using People.Domain.Repositories;
using Setup.Domain.Exceptions;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Queries;

public sealed record GetAccountProfileQuery(Guid AccountId) : IRequest<AccountProfileResponse>;

public sealed class GetAccountProfileHandler(
    IRepository<Account> accounts,
    IPersonRepository persons,
    IUserPermissionRepository userPermissions
) : IRequestHandler<GetAccountProfileQuery, AccountProfileResponse>
{
    public async Task<AccountProfileResponse> Handle(
        GetAccountProfileQuery request,
        CancellationToken ct
    )
    {
        var account = await accounts
            .Query()
            .FirstOrDefaultAsync(a => a.Id == request.AccountId, ct);
        if (account is null)
            throw new NotFoundException("Cuenta no encontrada.");

        NaturalPersonProfileDto? personDto = null;
        if (account.PersonId is { } personId)
        {
            var person = await persons.FindByIdAsync(personId, ct);
            if (person is NaturalPerson natural)
                personDto = AccountPersonLink.ToProfileDto(natural);
        }

        var roles = await userPermissions.GetRoleNamesAsync(account.Id, ct);
        var permissions = await userPermissions.GetPermissionKeysAsync(account.Id, ct);
        return account.ToProfileResponse(roles, permissions.ToList(), personDto);
    }
}
