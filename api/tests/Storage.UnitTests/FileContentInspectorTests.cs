using System.Text;
using Setup.Domain.Exceptions;
using Storage.Domain;
using Xunit;

namespace Storage.UnitTests;

/// <summary>
/// El tipo real de un archivo sale de sus bytes, no de lo que el cliente declara.
/// Estos tests fijan esa regla y sus límites conocidos (tipos sin firma).
/// </summary>
public class FileContentInspectorTests
{
    private const string Jpeg = "image/jpeg";
    private const string Png = "image/png";
    private const string Webp = "image/webp";
    private const string Gif = "image/gif";
    private const string Pdf = "application/pdf";
    private const string Svg = "image/svg+xml";
    private const string Csv = "text/csv";
    private const string Docx =
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string Doc = "application/msword";
    private const string Xls = "application/vnd.ms-excel";

    private static byte[] JpegBytes => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static byte[] PngBytes => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static byte[] GifBytes => Encoding.ASCII.GetBytes("GIF89a....");
    private static byte[] PdfBytes => Encoding.ASCII.GetBytes("%PDF-1.7\n");
    private static byte[] ZipBytes => [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x00, 0x00];
    private static byte[] OleBytes => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
    private static byte[] ExeBytes => [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00];

    private static byte[] WebpBytes =>
        [
            .. Encoding.ASCII.GetBytes("RIFF"),
            0x24,
            0x00,
            0x00,
            0x00,
            .. Encoding.ASCII.GetBytes("WEBP"),
            .. Encoding.ASCII.GetBytes("VP8 "),
        ];

    private static byte[] WavBytes =>
        [
            .. Encoding.ASCII.GetBytes("RIFF"),
            0x24,
            0x00,
            0x00,
            0x00,
            .. Encoding.ASCII.GetBytes("WAVE"),
            .. Encoding.ASCII.GetBytes("fmt "),
        ];

    // ── El caso del issue #74 ────────────────────────────────────────

    [Fact]
    public void Un_pdf_renombrado_a_jpg_se_resuelve_como_pdf_no_como_lo_declarado()
    {
        var resolved = FileContentInspector.ResolveContentType(PdfBytes, Jpeg);

        Assert.Equal(Pdf, resolved);
    }

    [Fact]
    public void Un_jpeg_declarado_como_png_se_corrige_a_jpeg()
    {
        var resolved = FileContentInspector.ResolveContentType(JpegBytes, Png);

        Assert.Equal(Jpeg, resolved);
    }

    // ── Tipos con firma: los bytes mandan ────────────────────────────

    [Fact]
    public void Un_jpeg_legitimo_se_acepta()
    {
        Assert.Equal(Jpeg, FileContentInspector.ResolveContentType(JpegBytes, Jpeg));
    }

    [Fact]
    public void Un_png_legitimo_se_acepta()
    {
        Assert.Equal(Png, FileContentInspector.ResolveContentType(PngBytes, Png));
    }

    [Fact]
    public void Un_gif_legitimo_se_acepta()
    {
        Assert.Equal(Gif, FileContentInspector.ResolveContentType(GifBytes, Gif));
    }

    [Fact]
    public void Un_webp_legitimo_se_acepta_pese_a_que_su_firma_tiene_offset()
    {
        Assert.Equal(Webp, FileContentInspector.ResolveContentType(WebpBytes, Webp));
    }

    [Fact]
    public void Un_riff_que_no_es_webp_declarado_webp_se_rechaza()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType(WavBytes, Webp)
        );
    }

    [Fact]
    public void Un_ejecutable_renombrado_a_jpg_se_rechaza()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType(ExeBytes, Jpeg)
        );
    }

    [Fact]
    public void Sin_tipo_declarado_los_bytes_igual_resuelven_el_tipo()
    {
        Assert.Equal(Pdf, FileContentInspector.ResolveContentType(PdfBytes, null));
    }

    // ── Tipos de familia: se verifica la familia, no el miembro ──────

    [Theory]
    [InlineData(Docx)]
    [InlineData(Xlsx)]
    public void Un_contenedor_zip_conserva_el_miembro_declarado_de_su_familia(string declared)
    {
        Assert.Equal(declared, FileContentInspector.ResolveContentType(ZipBytes, declared));
    }

    [Theory]
    [InlineData(Doc)]
    [InlineData(Xls)]
    public void Un_contenedor_ole_conserva_el_miembro_declarado_de_su_familia(string declared)
    {
        Assert.Equal(declared, FileContentInspector.ResolveContentType(OleBytes, declared));
    }

    [Fact]
    public void Un_zip_declarado_como_imagen_se_rechaza()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType(ZipBytes, Jpeg)
        );
    }

    [Fact]
    public void Un_docx_que_no_es_un_zip_se_rechaza()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType(ExeBytes, Docx)
        );
    }

    // ── Tipos sin firma: límite conocido, no olvido ──────────────────

    [Fact]
    public void Un_csv_se_acepta_por_lo_declarado_porque_no_tiene_firma()
    {
        var csv = Encoding.UTF8.GetBytes("nombre,ruc\nAcme,20123456789\n");

        Assert.Equal(Csv, FileContentInspector.ResolveContentType(csv, Csv));
    }

    [Fact]
    public void Un_binario_declarado_csv_se_rechaza_por_no_ser_texto()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType(ExeBytes, Csv)
        );
    }

    [Fact]
    public void Un_svg_se_acepta_si_al_menos_empieza_como_xml()
    {
        var svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>");

        Assert.Equal(Svg, FileContentInspector.ResolveContentType(svg, Svg));
    }

    [Fact]
    public void Un_svg_con_preambulo_xml_se_acepta()
    {
        var svg = Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?>\n<svg></svg>");

        Assert.Equal(Svg, FileContentInspector.ResolveContentType(svg, Svg));
    }

    [Fact]
    public void Un_binario_renombrado_a_svg_se_rechaza()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType(ExeBytes, Svg)
        );
    }

    // ── Bordes ──────────────────────────────────────────────────────

    [Fact]
    public void Un_buffer_mas_corto_que_la_firma_no_revienta_y_se_rechaza_como_tipo_con_firma()
    {
        Assert.Throws<DomainException>(() =>
            FileContentInspector.ResolveContentType([0xFF, 0xD8], Jpeg)
        );
    }

    [Fact]
    public void Un_buffer_vacio_no_revienta()
    {
        Assert.Throws<DomainException>(() => FileContentInspector.ResolveContentType([], Jpeg));
    }

    [Fact]
    public void Un_contenedor_zip_con_tipo_declarado_fuera_del_catalogo_conserva_lo_declarado()
    {
        // Un .zip o un .pptx legítimo: los bytes son ZIP pero su MIME no está en el catálogo,
        // así que no hay con qué confrontarlo. Se respeta, igual que cualquier otro tipo
        // desconocido — degradarlo a octet-stream sería inventar una mentira distinta.
        Assert.Equal(
            "application/zip",
            FileContentInspector.ResolveContentType(ZipBytes, "application/zip")
        );
    }

    [Fact]
    public void Un_contenedor_ole_con_tipo_declarado_fuera_del_catalogo_conserva_lo_declarado()
    {
        Assert.Equal(
            "application/vnd.ms-outlook",
            FileContentInspector.ResolveContentType(OleBytes, "application/vnd.ms-outlook")
        );
    }

    [Fact]
    public void Un_tipo_declarado_fuera_del_catalogo_se_devuelve_tal_cual()
    {
        var texto = Encoding.UTF8.GetBytes("hola");

        Assert.Equal("text/plain", FileContentInspector.ResolveContentType(texto, "text/plain"));
    }
}
