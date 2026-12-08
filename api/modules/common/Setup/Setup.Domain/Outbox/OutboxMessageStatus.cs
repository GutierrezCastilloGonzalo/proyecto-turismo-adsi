namespace Setup.Domain.Outbox;

public enum OutboxMessageStatus
{
    Pending = 0,
    Processing = 1,
    Succeeded = 2,
    Failed = 3,
    Dead = 4,
}
