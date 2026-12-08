using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>Asesor comercial 1:1 sobre NaturalPerson. AccountId opcional (sin FK a Auth).</summary>
public sealed class Seller : AggregateRoot
{
    public Guid PersonId { get; private set; }
    public People.Domain.Entities.Person Person { get; private set; } = null!;
    public Guid? AccountId { get; private set; }

    private Seller() { }

    public Seller(Guid personId, Guid? accountId = null)
    {
        DomainException.ThrowIf(personId == Guid.Empty, "La persona es obligatoria.");
        PersonId = personId;
        AccountId = accountId;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void SetAccount(Guid? accountId)
    {
        AccountId = accountId;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
