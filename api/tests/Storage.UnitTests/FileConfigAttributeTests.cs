using System.Text;
using Setup.Domain.Exceptions;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Xunit;

namespace Storage.UnitTests;

/// <summary>
/// La validación de un upload contra la config declarada en la entidad. El tipo que se confronta
/// con la lista blanca es el que dicen los bytes, y el tamaño es el del buffer: ninguno de los
/// dos es una afirmación del cliente.
/// </summary>
public class FileConfigAttributeTests
{
    private static FileConfigAttribute ImagesConfig =>
        new() { MaxSizeBytes = 5 * 1024 * 1024, Presets = [ContentTypePreset.Images] };

    private static byte[] JpegBytes => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    private static byte[] PdfBytes => Encoding.ASCII.GetBytes("%PDF-1.7\n");
    private static byte[] ExeBytes => [0x4D, 0x5A, 0x90, 0x00];

    [Fact]
    public void Un_pdf_renombrado_a_jpg_no_pasa_una_config_de_imagenes()
    {
        var ex = Assert.Throws<DomainException>(() =>
            ImagesConfig.ValidateContent(PdfBytes, "image/jpeg")
        );

        Assert.Contains("application/pdf", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_ejecutable_renombrado_a_jpg_no_pasa_una_config_de_imagenes()
    {
        Assert.Throws<DomainException>(() => ImagesConfig.ValidateContent(ExeBytes, "image/jpeg"));
    }

    [Fact]
    public void Un_jpeg_legitimo_pasa_y_devuelve_su_tipo_real_aunque_se_haya_declarado_otro()
    {
        var effective = ImagesConfig.ValidateContent(JpegBytes, "image/png");

        Assert.Equal("image/jpeg", effective);
    }

    [Fact]
    public void El_tope_de_tamano_se_mide_sobre_el_buffer_no_sobre_lo_declarado()
    {
        var config = new FileConfigAttribute
        {
            MaxSizeBytes = 4,
            Presets = [ContentTypePreset.Images],
        };

        var ex = Assert.Throws<DomainException>(() => config.ValidateContent(JpegBytes, null));

        Assert.Contains("tamaño máximo", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Omitir_el_content_type_no_saltea_la_lista_blanca()
    {
        // Sin header Content-Type y con bytes sin firma reconocida, no hay tipo que confrontar.
        // Antes eso salteaba el chequeo entero (`contentType is not null && ...`) y el archivo
        // entraba: el mismo agujero del #74, por la puerta de al lado.
        var html = Encoding.UTF8.GetBytes("<html><body>hola</body></html>");

        Assert.Throws<DomainException>(() => ImagesConfig.ValidateContent(html, null));
    }

    [Fact]
    public void Sin_lista_blanca_declarada_no_se_restringe_el_tipo()
    {
        // Una config sin Presets ni AcceptedContentTypes no expresa restricción de tipo:
        // sólo tope de tamaño. Cerrar el caso anterior no debe convertirla en una lista vacía
        // que rechaza todo.
        var config = new FileConfigAttribute { MaxSizeBytes = 1024 };

        Assert.Null(config.ValidateContent(Encoding.UTF8.GetBytes("cualquier cosa"), null));
    }

    [Fact]
    public void Un_pdf_legitimo_pasa_una_config_de_pdf()
    {
        var config = new FileConfigAttribute
        {
            MaxSizeBytes = 10 * 1024 * 1024,
            Presets = [ContentTypePreset.Pdf],
        };

        Assert.Equal("application/pdf", config.ValidateContent(PdfBytes, "application/pdf"));
    }
}
