using QuestPDF.Infrastructure;

namespace Documents.Pdf;

/// <summary>
/// Configuración de proceso de QuestPDF.
/// </summary>
/// <remarks>
/// Se llama una vez al registrar el módulo, no dentro de cada generación: la licencia es estado
/// global del proceso y meterla en el camino caliente obliga a sincronizar en cada descarga.
/// </remarks>
public static class PdfEngine
{
    private static int _configured;

    public static void EnsureConfigured()
    {
        if (Interlocked.Exchange(ref _configured, 1) == 1)
            return;

        QuestPDF.Settings.License = LicenseType.Community;
        // Un texto más ancho que su celda se recorta en vez de tumbar la generación entera.
        QuestPDF.Settings.EnableDebugging = false;
        QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;
    }
}
