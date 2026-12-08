namespace Setup.Domain.Attributes;

/// <summary>
/// Decora una clase marker de <see cref="Setup.Domain.Entities.ILockOwner"/>
/// con un label legible para los mensajes de error de bloqueo.
///
/// <para>
/// Pensado específicamente para markers que NO son entidades de dominio
/// (típicamente seeders o singletons del sistema), donde aplicar
/// <see cref="EntityLabelAttribute"/> sería semánticamente incorrecto —
/// EntityLabel se usa también en EntityRegistry, audit y UI, dando significado
/// más amplio que "etiqueta para errores de lock".
/// </para>
/// <para>
/// Las entidades de dominio que ya tienen <see cref="EntityLabelAttribute"/>
/// no necesitan este atributo: <c>LockSource.For&lt;TOwner&gt;()</c> usa
/// LockOwnerLabel si está presente, sino cae en EntityLabel, sino en
/// <c>nameof(TOwner)</c>.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class LockOwnerLabelAttribute(string singular) : Attribute
{
    public string Singular { get; } = singular;
}
