namespace Setup.Domain.ValueObjects;

/// <summary>
/// Estado EFECTIVO del locking de una entidad — la unión computada de
/// <see cref="Setup.Domain.Entities.BaseEntity.EntityLock"/> + todas las
/// <see cref="LockEntry"/> per-registro, resuelta como "most-restrictive wins".
///
/// <para>
/// Es un VO sibling de <see cref="LockConfiguration"/>:
/// </para>
/// <list type="bullet">
///   <item>
///     <c>LockConfiguration</c> es el shape que <b>se autora</b> al definir un
///     lock (vía <c>For&lt;T&gt;().Pick(...).PreventDeletionAndArchiving()</c>).
///   </item>
///   <item>
///     <c>EffectiveLockConfiguration</c> es el shape que se <b>computa y
///     expone</b> al consumidor (frontend, telemetry, error messages). Trae lo
///     necesario para gatear UI sin que el cliente conozca la dualidad
///     Pick/Omit del autoring (<see cref="Fields"/> siempre lista los que ESTÁN
///     bloqueados — sin importar si vienen de Pick o de Omit del origen).
///   </item>
/// </list>
///
/// <para>
/// <see cref="Sources"/> aporta la atribución por fuente (Owner del
/// <see cref="LockSource"/> de cada entry) sin tener que explicar QUÉ bloquea
/// cada una — para eso, el método de dominio <c>EntriesLocking(field)</c> sigue
/// disponible. Acá solo importa quién contribuyó al estado efectivo.
/// </para>
/// </summary>
public sealed record EffectiveLockConfiguration
{
    /// <summary>
    /// Siempre <see cref="LockStrategy.Pick"/> en la salida: el cliente solo
    /// tiene que preguntar "¿está este field en la lista?" — no necesita
    /// conocer la semántica Pick/Omit del autoring.
    /// </summary>
    public LockStrategy Strategy { get; init; } = LockStrategy.Pick;

    /// <summary>Fields que ESTÁN bloqueados (unión cross-origen).</summary>
    public IReadOnlyList<string> Fields { get; init; } = [];

    /// <summary>True si cualquier origen previene Delete físico.</summary>
    public bool PreventDelete { get; init; }

    /// <summary>True si cualquier origen previene Archive (soft-delete).</summary>
    public bool PreventArchive { get; init; }

    /// <summary>
    /// Valores bloqueados por field — un field puede estar libre pero con
    /// ciertos valores prohibidos (transiciones de status, etc.). Null si no
    /// hay value blocks.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? BlockedValues { get; init; }

    /// <summary>
    /// Atribución: <see cref="LockSource.OwnerLabel"/> de cada fuente que contribuyó
    /// al estado — labels humanos en el idioma del dominio (ej. "Catálogo del sistema
    /// (incidencias INFORME)", "Transferencia externa"). Pensado para mostrar directo
    /// en tooltips ("Bloqueado por X") sin que el front haga ningún mapeo. Si la entry
    /// no traía <see cref="LockSource.OwnerLabel"/>, se usa el <c>Owner</c> crudo como
    /// fallback. Si la entidad tiene <c>EntityLock</c> activo, se incluye el sentinel
    /// <see cref="EntityLockSourceLabel"/> ("Sistema") porque el lock type-level no
    /// tiene <see cref="LockSource"/>.
    /// </summary>
    public IReadOnlyList<string> Sources { get; init; } = [];

    /// <summary>
    /// Sentinel para representar el origen "EntityLock" (type-level) en
    /// <see cref="Sources"/>. El lock entity-level no tiene <see cref="LockSource"/>
    /// porque es definición de la clase, no entry persistida — para el cliente, el
    /// "dueño" conceptual es el sistema mismo.
    /// </summary>
    public const string EntityLockSourceLabel = "Sistema";

    /// <summary>VO vacío — entidad sin ningún lock activo.</summary>
    public static readonly EffectiveLockConfiguration None = new();

    /// <summary>Atajo: true si hay al menos un field bloqueado.</summary>
    public bool HasFieldLocks => Fields.Count > 0;

    /// <summary>Atajo: true si hay al menos un value block configurado.</summary>
    public bool HasBlockedValues => BlockedValues is { Count: > 0 };
}
