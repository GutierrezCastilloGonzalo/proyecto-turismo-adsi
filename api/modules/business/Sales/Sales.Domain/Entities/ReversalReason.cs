using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Motivo de reversión/revivido de una reserva (catálogo global). El motivo es obligatorio en toda
/// reversión junto al detalle libre; "Otro" exige detalle sí o sí (ver comandos).
/// </summary>
public sealed class ReversalReason : AggregateRoot
{
    public const int NameMaxLength = 120;

    public string Name { get; private set; } = null!;

    private ReversalReason() { }

    public ReversalReason(string name)
    {
        Rename(name);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Rename(string name)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(name), "El motivo es obligatorio.");
        var trimmed = name.Trim();
        DomainException.ThrowIf(
            trimmed.Length > NameMaxLength,
            $"El motivo no puede superar {NameMaxLength} caracteres."
        );
        Name = trimmed;
        TouchUpdatedAt();
    }
}
