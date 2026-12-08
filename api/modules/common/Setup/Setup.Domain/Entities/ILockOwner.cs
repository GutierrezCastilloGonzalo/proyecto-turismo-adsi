namespace Setup.Domain.Entities;

/// <summary>
/// Marker para tipos que pueden actuar como dueños de un lock. La constraint
/// en <see cref="Setup.Domain.ValueObjects.LockSource.For{TOwner}"/> exige
/// implementar esta interfaz, lo que sirve como documentación intencional —
/// "esta clase aplica locks a otras entidades".
///
/// <para>
/// La key del owner (lo que se persiste en jsonb y se compara en <c>Unlock</c>)
/// se deriva automáticamente vía <c>nameof</c> en
/// <see cref="Setup.Domain.ValueObjects.LockSource.For{TOwner}"/>. No hay que
/// declarar nada extra en el implementador.
/// </para>
/// <para>
/// El label humano para mensajes de error se resuelve desde
/// <see cref="Setup.Domain.Attributes.EntityLabelAttribute"/> sobre la clase;
/// si no está, se usa <c>nameof(Class)</c>.
/// </para>
/// <para>
/// Para seeders y otros singletons que no son entidades persistidas, basta con
/// crear una clase marcador vacía que implemente esta interfaz (ej.
/// <c>class ProductCatalogSeeder : ILockOwner { }</c>).
/// </para>
/// </summary>
public interface ILockOwner { }
