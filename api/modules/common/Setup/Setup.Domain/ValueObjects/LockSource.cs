using System.Reflection;
using Setup.Domain.Attributes;
using Setup.Domain.Entities;

namespace Setup.Domain.ValueObjects;

/// <summary>
/// Identidad estructurada del dueño de un <see cref="LockEntry"/>. Reemplaza
/// el patrón string ad-hoc (<c>"external-transfer:{id}"</c>) por un record
/// inmutable con campos tipados.
///
/// <para>
/// Para construirlo, usá siempre la factoría <see cref="For{TOwner}(Guid?, string?)"/>
/// — deriva <see cref="Owner"/> via <c>nameof(TOwner)</c> (estable a refactors)
/// y <see cref="OwnerLabel"/> desde <see cref="EntityLabelAttribute"/> si está
/// presente. Esto evita que cada handler invente su propio prefijo.
/// </para>
/// </summary>
/// <param name="Owner">
/// Key estable y persistible del tipo dueño (ej. <c>"ExternalTransfer"</c>).
/// Se compara por igualdad exacta para hacer match en <c>Unlock</c>.
/// </param>
/// <param name="Id">
/// Id de la instancia dueña, cuando aplica. <c>null</c> para singletons como
/// seeders. Cuando no es null, se incluye en el match de <c>Unlock</c> para
/// liberar solo la entry de esa instancia específica.
/// </param>
/// <param name="Reason">
/// Mensaje legible que explica por qué se aplicó este lock. Se persiste con la
/// entry y se muestra en errores de <see cref="Setup.Infrastructure"/>.
/// </param>
/// <param name="OwnerLabel">
/// Label humano del tipo dueño (singular, desde <see cref="EntityLabelAttribute"/>).
/// Se persiste para que mensajes históricos sigan siendo legibles aunque el
/// label de la clase cambie en el futuro.
/// </param>
public record LockSource(
    string Owner,
    Guid? Id = null,
    string? Reason = null,
    string? OwnerLabel = null
)
{
    /// <summary>
    /// Construye un LockSource para el tipo <typeparamref name="TOwner"/>.
    /// Usa <c>nameof(TOwner)</c> como key (estable a renames vía refactor) y
    /// resuelve el label en cascada:
    /// <list type="number">
    ///   <item><see cref="LockOwnerLabelAttribute"/> — específico para markers no-entidad.</item>
    ///   <item><see cref="EntityLabelAttribute"/> — entidades de dominio ya lo tienen.</item>
    ///   <item><c>nameof(TOwner)</c> — fallback final.</item>
    /// </list>
    /// </summary>
    public static LockSource For<TOwner>(Guid? id = null, string? reason = null)
        where TOwner : ILockOwner
    {
        var type = typeof(TOwner);
        var label =
            type.GetCustomAttribute<LockOwnerLabelAttribute>(inherit: false)?.Singular
            ?? type.GetCustomAttribute<EntityLabelAttribute>(inherit: false)?.Singular
            ?? type.Name;
        return new LockSource(Owner: type.Name, Id: id, Reason: reason, OwnerLabel: label);
    }

    /// <summary>
    /// Match para <c>Unlock</c>: dos sources se consideran "el mismo lock" si
    /// matchean en <see cref="Owner"/> y <see cref="Id"/>. <see cref="Reason"/>
    /// y <see cref="OwnerLabel"/> son metadata informativa que no participa en
    /// la equivalencia.
    /// </summary>
    public bool Matches(LockSource other) => Owner == other.Owner && Id == other.Id;
}
