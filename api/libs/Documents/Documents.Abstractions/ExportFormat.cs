namespace Documents.Abstractions;

/// <summary>
/// Formatos de salida.
/// </summary>
/// <remarks>
/// Se llama <c>ExportFormat</c> y no <c>DocumentFormat</c> porque ClosedXML arrastra el SDK de
/// OpenXML, cuyo espacio de nombres raíz es <c>DocumentFormat</c>: el nombre obvio colisiona en
/// todo proyecto que además genere .xlsx, incluido el composition root.
/// </remarks>
public enum ExportFormat
{
    Pdf = 1,
    Xlsx = 2,
    Csv = 3,
}

public static class ExportFormatExtensions
{
    public static string ContentType(this ExportFormat format) =>
        format switch
        {
            ExportFormat.Pdf => "application/pdf",
            ExportFormat.Xlsx =>
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ExportFormat.Csv => "text/csv; charset=utf-8",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
        };

    public static string Extension(this ExportFormat format) =>
        format switch
        {
            ExportFormat.Pdf => ".pdf",
            ExportFormat.Xlsx => ".xlsx",
            ExportFormat.Csv => ".csv",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
        };
}
