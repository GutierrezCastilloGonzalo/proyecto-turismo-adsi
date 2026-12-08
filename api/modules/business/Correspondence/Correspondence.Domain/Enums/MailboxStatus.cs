namespace Correspondence.Domain.Enums;

public enum MailboxStatus
{
    Active = 0,

    /// <summary>Las credenciales dejaron de funcionar (ej. contraseña de aplicación revocada).</summary>
    Invalid = 1,

    Disabled = 2,
}
