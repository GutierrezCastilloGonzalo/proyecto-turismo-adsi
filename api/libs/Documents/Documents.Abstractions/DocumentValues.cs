using System.Globalization;

namespace Documents.Abstractions;

/// <summary>Qué es un valor, para que los tres formatos lo muestren igual.</summary>
public enum DocumentValueKind
{
    Text = 0,
    Integer = 1,
    Number = 2,
    Money = 3,
    Percent = 4,
    Date = 5,
    DateTime = 6,
    Boolean = 7,
}

/// <summary>
/// El formateo vive acá y en ningún otro lado. En la librería de la que salió esta, cada documento
/// traía su propio <c>FormatMoney</c> y su propio <c>FormatDate</c>, y con el tiempo dejaron de
/// coincidir entre sí.
/// </summary>
public static class DocumentValues
{
    /// <summary>Máscaras de Excel (no son format strings de .NET: van en minúscula y con m/d/yyyy).</summary>
    public static string ExcelNumberFormat(DocumentValueKind kind) =>
        kind switch
        {
            DocumentValueKind.Integer => "#,##0",
            DocumentValueKind.Number => "#,##0.##",
            DocumentValueKind.Money => "#,##0.00",
            DocumentValueKind.Percent => "0.0%",
            DocumentValueKind.Date => "dd/mm/yyyy",
            DocumentValueKind.DateTime => "dd/mm/yyyy hh:mm",
            _ => string.Empty,
        };

    /// <summary>Representación textual, la que usan PDF y CSV.</summary>
    public static string Text(object? value, DocumentValueKind kind, DocumentContext context)
    {
        if (value is null)
            return string.Empty;

        var culture = context.Culture;

        return kind switch
        {
            DocumentValueKind.Integer => AsDecimal(value)?.ToString("N0", culture)
                ?? Fallback(value, culture),
            DocumentValueKind.Number => AsDecimal(value)?.ToString("N2", culture)
                ?? Fallback(value, culture),
            DocumentValueKind.Money => AsDecimal(value)?.ToString("N2", culture)
                ?? Fallback(value, culture),
            DocumentValueKind.Percent => AsDecimal(value)?.ToString("P1", culture)
                ?? Fallback(value, culture),
            DocumentValueKind.Date => AsDate(value, context)?.ToString("dd/MM/yyyy", culture)
                ?? Fallback(value, culture),
            DocumentValueKind.DateTime => AsDate(value, context)
                ?.ToString("dd/MM/yyyy HH:mm", culture)
                ?? Fallback(value, culture),
            DocumentValueKind.Boolean => value is bool flag
                ? flag
                    ? "Sí"
                    : "No"
                : Fallback(value, culture),
            _ => Fallback(value, culture),
        };
    }

    /// <summary>
    /// El valor tipado, para que Excel guarde un número como número y se pueda sumar en la hoja.
    /// Devuelve <c>null</c> cuando corresponde escribirlo como texto.
    /// </summary>
    public static object? Typed(object? value, DocumentValueKind kind, DocumentContext context) =>
        kind switch
        {
            DocumentValueKind.Integer
            or DocumentValueKind.Number
            or DocumentValueKind.Money
            or DocumentValueKind.Percent => AsDecimal(value),
            DocumentValueKind.Date or DocumentValueKind.DateTime => AsDate(
                value,
                context
            )?.DateTime,
            DocumentValueKind.Boolean => value as bool?,
            _ => null,
        };

    public static decimal? AsDecimal(object? value) =>
        value switch
        {
            null => null,
            decimal number => number,
            int number => number,
            long number => number,
            short number => number,
            double number => (decimal)number,
            float number => (decimal)number,
            string text
                when decimal.TryParse(
                    text,
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out var parsed
                ) => parsed,
            _ => null,
        };

    public static DateTimeOffset? AsDate(object? value, DocumentContext context) =>
        value switch
        {
            null => null,
            DateTimeOffset instant => context.ToLocal(instant),
            DateTime date => date.Kind == DateTimeKind.Utc
                ? context.ToLocal(new DateTimeOffset(date))
                : new DateTimeOffset(date, TimeSpan.Zero),
            DateOnly day => new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            _ => null,
        };

    private static string Fallback(object value, CultureInfo culture) =>
        value as string ?? Convert.ToString(value, culture) ?? string.Empty;
}
