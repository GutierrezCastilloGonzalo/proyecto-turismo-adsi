using System.Threading.Channels;
using Correspondence.Application;

namespace Correspondence.Infrastructure.Workers;

/// <summary>
/// Implementación in-process de <see cref="IMailboxWatchSignal"/> sobre un
/// <see cref="Channel{T}"/> — productor/consumidor estándar de .NET para avisar al
/// <see cref="GmailIdleWatcherService"/> sin sondear la base de datos.
/// </summary>
internal sealed class MailboxWatchSignal : IMailboxWatchSignal
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false }
    );

    public ChannelReader<Guid> Reader => _channel.Reader;

    public void NotifyMailboxChanged(Guid accountId) => _channel.Writer.TryWrite(accountId);
}
