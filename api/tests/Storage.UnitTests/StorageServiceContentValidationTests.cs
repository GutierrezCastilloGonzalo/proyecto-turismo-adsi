using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Setup.Domain.Exceptions;
using Storage.Abstractions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Storage.Domain.ValueObjects;
using Storage.Infrastructure;
using Xunit;

namespace Storage.UnitTests;

/// <summary>
/// Que el camino real de subida <b>llame</b> a la validación de contenido, no sólo que el helper
/// de dominio funcione. El rechazo ocurre antes de construir el cliente S3, así que estos tests
/// no tocan la red: si el cableado faltara, la llamada seguiría hasta R2 y fallaría con otra
/// excepción — que es exactamente lo que los delata.
/// <para>
/// <c>Integration.Tests</c> no cubre esto: sustituye todo <c>IStorageService</c> por un fake.
/// </para>
/// </summary>
public class StorageServiceContentValidationTests
{
    private sealed class Documento : IFileStorable
    {
        public static string StorageBasePath => "test-docs/{id}";

        [FileConfig(MaxSizeBytes = 5 * 1024 * 1024, Presets = [ContentTypePreset.Images])]
        public StoredFile? Foto { get; set; }

        [FileConfig(
            MaxSizeBytes = 10 * 1024 * 1024,
            Presets = [ContentTypePreset.Images],
            PathSuffix = "adjuntos"
        )]
        public List<StoredFile> Adjuntos { get; set; } = [];
    }

    private static StorageService CreateService() =>
        new(
            Options.Create(
                new StorageSettings
                {
                    AccountId = "cuenta-inexistente",
                    BucketName = "bucket-inexistente",
                    PublicUrl = "https://storage.invalid",
                }
            ),
            NullLogger<StorageService>.Instance
        );

    /// <summary>Un ejecutable (PE, <c>4D 5A</c>) renombrado: no matchea NINGUNA firma del
    /// catálogo, y el tipo declarado exige una. Ese es el caso que el camino raw rechaza —
    /// un PDF disfrazado, en cambio, se corrige a application/pdf y sigue, porque ahí no hay
    /// lista blanca que lo pare.</summary>
    private static StorageFileDto ExeDisfrazadoDeJpg =>
        new([0x4D, 0x5A, 0x90, 0x00], "foto.jpg", ContentType: "image/jpeg", Size: 4);

    private static StorageFileDto PdfDisfrazadoDeJpg =>
        new(
            Encoding.ASCII.GetBytes("%PDF-1.7\n"),
            "no-es-imagen.jpg",
            ContentType: "image/jpeg",
            Size: 9
        );

    [Fact]
    public async Task Subir_un_pdf_renombrado_a_jpg_a_una_propiedad_de_imagenes_se_rechaza()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.UploadForEntityAsync<Documento>(
                Guid.NewGuid(),
                nameof(Documento.Foto),
                PdfDisfrazadoDeJpg
            )
        );

        Assert.Contains("application/pdf", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task El_camino_raw_rechaza_con_DomainException_para_que_salga_422_y_no_500()
    {
        // Los adjuntos de Tickets y los membretes de Organization suben por UploadFileAsync
        // directo. Si el rechazo cae dentro del try/catch que reenvuelve todo en
        // InvalidOperationException, GlobalExceptionHandler lo mapea a 500 en vez de 422:
        // el usuario ve "Error interno" en vez de "el archivo no es lo que dice ser".
        var service = CreateService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.UploadFileAsync(
                ExeDisfrazadoDeJpg,
                new StorageUploadOptions(Path: "tickets/x", ContentType: "image/jpeg")
            )
        );
    }

    [Fact]
    public void La_extension_de_la_key_sale_del_tipo_real_no_del_declarado()
    {
        // GenerateKey corría antes de resolver el tipo, así que en el camino raw un PDF
        // disfrazado quedaba guardado como .jpg aunque su Content-Type fuera application/pdf.
        var (key, _, _) = StorageService.GenerateKey(
            PdfDisfrazadoDeJpg,
            new StorageUploadOptions(Path: "tickets/x"),
            "application/pdf"
        );

        Assert.EndsWith(".pdf", key, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_subida_multiple_tambien_valida_el_contenido_de_cada_archivo()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.UploadManyForEntityAsync<Documento>(
                Guid.NewGuid(),
                d => d.Adjuntos,
                [PdfDisfrazadoDeJpg]
            )
        );
    }
}
