namespace Correspondence.Domain.Enums;

public enum EmailMessageStatus
{
    /// <summary>Saliente, en espera de ser entregado por el outbox.</summary>
    Queued = 0,

    Sent = 1,
    Failed = 2,

    /// <summary>Entrante, ya sincronizado desde IMAP.</summary>
    Received = 3,
}
