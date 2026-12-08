using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Suppliers.Domain.Entities;

/// <summary>Rol comercial 1:1 sobre una Person. Identidad y contactos viven en people.</summary>
public sealed class Supplier : AggregateRoot
{
    public Guid PersonId { get; private set; }
    public People.Domain.Entities.Person Person { get; private set; } = null!;
    public Guid CategoryId { get; private set; }
    public SupplierCategory Category { get; private set; } = null!;

    private Supplier() { }

    public Supplier(Guid personId, Guid categoryId)
    {
        DomainException.ThrowIf(personId == Guid.Empty, "La persona es obligatoria.");
        DomainException.ThrowIf(categoryId == Guid.Empty, "La categoría es obligatoria.");
        PersonId = personId;
        CategoryId = categoryId;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateCategory(Guid categoryId)
    {
        DomainException.ThrowIf(categoryId == Guid.Empty, "La categoría es obligatoria.");
        CategoryId = categoryId;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();
}
