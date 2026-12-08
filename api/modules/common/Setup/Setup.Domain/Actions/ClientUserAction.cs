using System.Text.Json.Serialization;

namespace Setup.Domain.Actions;

/// <summary>
/// Acción polimórfica adjunta a un mensaje del backend hacia el usuario (toast, notificación
/// persistente, error).
/// </summary>
[JsonDerivedType(typeof(LinkAction), "Link")]
[JsonDerivedType(typeof(ApprovalAction), "Approval")]
public abstract record ClientUserAction;

public sealed record LinkAction(string Url, string Label = "Ver detalle") : ClientUserAction;

public sealed record ApprovalAction(
    string ApproveEndpoint,
    string RejectEndpoint,
    string? Body = null
) : ClientUserAction;
