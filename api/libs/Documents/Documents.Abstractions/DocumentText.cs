namespace Documents.Abstractions;

public static class DocumentText
{
    private static readonly char[] FormulaStarters = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>
    /// Neutraliza la inyección de fórmulas: una celda que arranca con <c>=</c>, <c>+</c>, <c>-</c>
    /// o <c>@</c> la ejecuta Excel al abrir el archivo, y el contenido puede venir de algo que
    /// escribió un cliente (el nombre de un titular, una referencia de pago).
    /// </summary>
    /// <remarks>
    /// A diferencia de la versión de la que salió esta, un número negativo no se toca: escapar
    /// "-150.00" lo convertía en texto y rompía el total de la columna.
    /// </remarks>
    public static string Safe(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (Array.IndexOf(FormulaStarters, value[0]) < 0)
            return value;

        if (DocumentValues.AsDecimal(value) is not null)
            return value;

        return "'" + value;
    }

    /// <summary>Nombre de archivo utilizable: sin ruta, sin caracteres prohibidos, sin acentos sueltos.</summary>
    public static string FileName(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        var name = Path.GetFileName(value.Trim());
        foreach (var invalid in Path.GetInvalidFileNameChars())
            name = name.Replace(invalid, '-');

        name = name.Trim('.', ' ', '-');
        return string.IsNullOrWhiteSpace(name) ? fallback : name;
    }

    /// <summary>Convierte un título en base de nombre de archivo: "Cuentas por cobrar" → "cuentas-por-cobrar".</summary>
    public static string Slug(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        var builder = new System.Text.StringBuilder(value.Length);
        var previousDash = false;

        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character) && character < 128)
            {
                builder.Append(character);
                previousDash = false;
                continue;
            }

            var replacement = character switch
            {
                'á' or 'à' or 'ä' or 'â' => 'a',
                'é' or 'è' or 'ë' or 'ê' => 'e',
                'í' or 'ì' or 'ï' or 'î' => 'i',
                'ó' or 'ò' or 'ö' or 'ô' => 'o',
                'ú' or 'ù' or 'ü' or 'û' => 'u',
                'ñ' => 'n',
                _ => '\0',
            };

            if (replacement != '\0')
            {
                builder.Append(replacement);
                previousDash = false;
                continue;
            }

            if (!previousDash && builder.Length > 0)
            {
                builder.Append('-');
                previousDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        return string.IsNullOrEmpty(slug) ? fallback : slug;
    }
}
