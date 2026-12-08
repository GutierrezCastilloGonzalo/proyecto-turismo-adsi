namespace Messaging.Abstractions;

[Flags]
public enum NotificationChannels
{
    None = 0,
    Toast = 1 << 0,
    Persistent = 1 << 1, // future: bell
    Email = 1 << 2,
    Push = 1 << 3,
    Sound = 1 << 4,
}
