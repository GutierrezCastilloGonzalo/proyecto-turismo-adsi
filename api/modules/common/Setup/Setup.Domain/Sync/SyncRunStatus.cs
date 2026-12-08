namespace Setup.Domain.Sync;

/// <summary>Vocabulario compartido por los subsistemas de sync (moneda ISO, tipo de cambio).</summary>
public enum SyncRunStatus
{
    Running,
    PreviewReady,
    Applied,
    Failed,

    /// <summary>
    /// La fuente respondió sin cotizaciones (p. ej. finde BCRP): el run cierra sin
    /// mover el cursor, así el próximo preview reintenta los mismos días.
    /// </summary>
    NoData,
}

/// <summary>Quién disparó la corrida.</summary>
public enum SyncRunTrigger
{
    Manual,
    Startup,
}

/// <summary>Fase de la corrida: sólo calculó el diff, o ya lo aplicó.</summary>
public enum SyncRunMode
{
    Preview,
    Apply,
}
