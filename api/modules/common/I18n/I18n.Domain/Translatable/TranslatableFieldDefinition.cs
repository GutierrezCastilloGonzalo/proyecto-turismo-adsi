namespace I18n.Domain.Translatable;

/// <summary>Campo traducible tipado. <paramref name="Field"/> es la clave canónica al persistir.</summary>
public sealed record TranslatableFieldDefinition(
    string Field,
    string Label,
    TranslatableFieldInput Input
);
