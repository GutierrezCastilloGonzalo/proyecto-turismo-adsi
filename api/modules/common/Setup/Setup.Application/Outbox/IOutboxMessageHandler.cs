namespace Setup.Application.Outbox;

public interface IOutboxMessageHandler
{
    string MessageType { get; }
    Task HandleAsync(string payloadJson, CancellationToken ct);
}
