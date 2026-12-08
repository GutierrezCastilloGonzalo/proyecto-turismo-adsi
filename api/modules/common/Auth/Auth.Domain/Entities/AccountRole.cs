using Setup.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>Vínculo N:M entre Account y AppRole.</summary>
public class AccountRole
{
    public Guid AccountId { get; private set; }
    public Guid RoleId { get; private set; }

    private AccountRole() { }

    public AccountRole(Guid accountId, Guid roleId)
    {
        DomainException.ThrowIf(accountId == Guid.Empty, "accountId inválido.");
        DomainException.ThrowIf(roleId == Guid.Empty, "roleId inválido.");

        AccountId = accountId;
        RoleId = roleId;
    }
}
