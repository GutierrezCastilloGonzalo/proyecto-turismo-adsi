namespace Setup.Domain.ValueObjects;

/// <summary>
/// Una entrada de bloqueo dentro del jsonb persistido en
/// <see cref="Setup.Domain.Entities.BaseEntity.LockEntries"/>.
///
/// <para>
/// Multi-owner por diseño: distintos sistemas/workflows pueden bloquear la
/// misma entidad sin pisarse. <see cref="Source"/> identifica al dueño
/// (tipo + id opcional + razón legible), y solo ese owner puede liberar su
/// propia entrada via <c>Unlock(source)</c>.
/// </para>
/// <para>
/// Las entries se evalúan con regla "most-restrictive wins" — un campo está
/// bloqueado si CUALQUIER entry lo bloquea. Mismo criterio para
/// <c>PreventDelete</c>, <c>PreventArchive</c> y <c>BlockedValues</c>.
/// </para>
/// </summary>
public record LockEntry(LockSource Source, LockConfiguration Config, DateTimeOffset LockedAt);
