using Setup.Domain.ValueObjects;

namespace I18n.Domain.Translatable;

/// <summary>Metadata de presentación de <see cref="TranslatableFieldInput"/> para el front.</summary>
public record TranslatableFieldInputInfo : IEnumValueObject<TranslatableFieldInput>
{
    public required TranslatableFieldInput Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public TranslatableFieldInputInfo(TranslatableFieldInput value, WordForms label, string code) =>
        (Value, Label, Code) = (value, label, code);

    private static readonly Dictionary<TranslatableFieldInput, TranslatableFieldInputInfo> Items =
        new()
        {
            [TranslatableFieldInput.Text] = new(
                TranslatableFieldInput.Text,
                new WordForms("Texto"),
                "TEXT"
            ),
            [TranslatableFieldInput.Textarea] = new(
                TranslatableFieldInput.Textarea,
                new WordForms("Texto multilínea"),
                "TEXTAREA"
            ),
            [TranslatableFieldInput.RichText] = new(
                TranslatableFieldInput.RichText,
                new WordForms("Texto enriquecido"),
                "RICHTEXT"
            ),
        };

    public static TranslatableFieldInputInfo From(TranslatableFieldInput value) => Items[value];

    public static IReadOnlyCollection<TranslatableFieldInputInfo> All => Items.Values;
}
