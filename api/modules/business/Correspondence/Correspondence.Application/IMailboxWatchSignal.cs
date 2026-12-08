namespace Correspondence.Application;

/// <summary>
/// Avisa al watcher de IMAP IDLE (Infrastructure) que el estado de un buzón cambió
/// (conectado, reconectado o desconectado), para que arranque o detenga su conexión
/// persistente sin tener que sondear la base de datos para detectarlo.
/// </summary>
public interface IMailboxWatchSignal
{
    void NotifyMailboxChanged(Guid accountId);
}
