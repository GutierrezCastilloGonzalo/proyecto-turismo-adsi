using Setup.Domain.Exceptions;
using Storage.Domain.Enums;

namespace Storage.Domain;

/// <summary>
/// Resuelve el tipo de contenido <b>real</b> de un archivo mirando sus bytes, no lo que el
/// cliente declaró. El <c>Content-Type</c> de un upload lo deduce el navegador de la extensión
/// del nombre —nunca abre el archivo—, así que tomarlo como verdad es creerle al cliente sobre
/// el cliente. Los bytes son el SSOT; el tipo declarado sólo sobrevive donde no hay firma que
/// lo contradiga.
/// <para>
/// El catálogo (<see cref="FileContentType"/>) se parte en tres:
/// </para>
/// <list type="bullet">
///   <item><b>Con firma</b> (JPEG, PNG, GIF, WebP, PDF): los bytes deciden el tipo. Si el
///   declarado no coincide, se corrige al real —la lista blanca de
///   <see cref="Attributes.FileConfigAttribute"/> decide después si ese tipo real se acepta.</item>
///   <item><b>De familia</b> (DOCX/XLSX son ZIP; DOC/XLS son OLE): se verifica la familia y se
///   conserva el miembro declarado. Distinguir DOCX de XLSX exige abrir el contenedor y leer
///   <c>[Content_Types].xml</c>: fuera de alcance mientras no haga falta.</item>
///   <item><b>Sin firma</b> (CSV, SVG): no hay nada que verificar. Se acepta el tipo declarado
///   tras un chequeo <i>estructural</i> (texto / XML) que descarta un binario renombrado, pero
///   que no prueba nada sobre el contenido. Es un límite conocido, no un olvido.</item>
/// </list>
/// <para>
/// SVG merece una advertencia aparte: es XML y puede llevar <c>&lt;script&gt;</c>. Servido como
/// <c>&lt;img src&gt;</c> es inerte —los navegadores no ejecutan script en contexto de imagen— y
/// por eso la infraestructura lo sube con <c>Content-Disposition: attachment</c>, que cierra el
/// camino de navegación directa. Inyectarlo <i>inline</i> en el DOM sí ejecuta: eso exige
/// sanitizarlo, y no está implementado (ver ADR-011 del base-backend-template).
/// </para>
/// </summary>
public static class FileContentInspector
{
    /// <summary>Bytes iniciales que se inspeccionan. Ninguna firma del catálogo pasa de 12.</summary>
    private const int HeadLength = 512;

    private enum SignatureFamily
    {
        None,
        Zip,
        Ole,
    }

    /// <summary>
    /// Devuelve el MIME type efectivo del archivo. Lanza <see cref="DomainException"/> cuando los
    /// bytes contradicen el tipo declarado.
    /// </summary>
    /// <param name="content">Contenido completo del archivo (sólo se leen los primeros bytes).</param>
    /// <param name="declaredContentType">Lo que el cliente afirmó. Sólo se usa donde no hay firma.</param>
    /// <returns>
    /// El MIME real cuando los bytes lo determinan; el declarado cuando el tipo no es verificable
    /// o está fuera del catálogo; <c>null</c> si no había tipo declarado y los bytes no alcanzan
    /// para elegir uno.
    /// </returns>
    public static string? ResolveContentType(
        ReadOnlySpan<byte> content,
        string? declaredContentType
    )
    {
        var head = content.Length > HeadLength ? content[..HeadLength] : content;

        if (DetectSignedType(head) is { } signed)
            return signed.ToMimeType();

        var declared = declaredContentType is null
            ? null
            : FileContentTypeExtensions.FromMimeType(declaredContentType);

        var family = DetectFamily(head);
        if (family is not SignatureFamily.None)
        {
            if (declared is { } member && FamilyOf(member) == family)
                return member.ToMimeType();

            // `declared` es null por DOS motivos distintos que no hay que confundir: no se declaró
            // tipo, o se declaró uno que no está en el catálogo (un .zip, un .pptx). En el segundo
            // caso no hay con qué confrontar la familia —igual que en la rama sin firma— y el
            // declarado se respeta; degradarlo a octet-stream sería cambiar una mentira por otra.
            // Sólo se rechaza cuando el declarado SÍ es del catálogo y contradice a los bytes.
            if (declared is null)
                return declaredContentType;

            throw Mismatch(declaredContentType);
        }

        if (declared is null)
            return declaredContentType;

        return declared switch
        {
            // Los únicos dos tipos del catálogo sin firma. Chequeo estructural, no verificación.
            FileContentType.ImageSvg => LooksLikeXml(head)
                ? declared.Value.ToMimeType()
                : throw Mismatch(declaredContentType),
            FileContentType.ApplicationCsv => LooksLikeText(head)
                ? declared.Value.ToMimeType()
                : throw Mismatch(declaredContentType),
            // Todo lo demás tiene firma —propia o de familia— y no apareció en los bytes.
            _ => throw Mismatch(declaredContentType),
        };
    }

    /// <summary>
    /// Si el objeto debe subirse con <c>Content-Disposition: attachment</c>, es decir servirse de
    /// forma que el navegador no lo renderice al navegar a su URL.
    /// <para>
    /// El eje no es "es una imagen" sino <b>¿lo puede ejecutar el navegador?</b>. Los tipos del
    /// catálogo son conocidos e inertes —salvo SVG, que es XML y puede llevar
    /// <c>&lt;script&gt;</c>—. Todo lo que el catálogo <b>no</b> conoce es contenido sobre el que
    /// nadie afirmó nada, y ahí entra <c>text/html</c>: no le aplica ningún tier de ADR-011 del base-backend-template y es
    /// más ejecutable que el SVG. Como los dos endpoints que suben por <c>UploadFileAsync</c>
    /// directo no declaran <c>[FileConfig]</c>, no tienen lista blanca que lo pare — servirlo
    /// inerte es lo que queda, y alcanza: un archivo que el navegador descarga no ejecuta nada.
    /// </para>
    /// <para>
    /// Lo que NO cambia: <c>&lt;img src&gt;</c> y <c>background-image</c> siguen funcionando
    /// —incluso para SVG—, porque el navegador no ejecuta script en contexto de imagen. Los tipos
    /// inertes del catálogo (PDF incluido) se siguen sirviendo inline, así que abrir un contrato
    /// en una pestaña sigue andando.
    /// </para>
    /// </summary>
    public static bool MustBeServedInert(string? contentType) =>
        contentType is null
        || FileContentTypeExtensions.FromMimeType(contentType) is null or FileContentType.ImageSvg;

    private static DomainException Mismatch(string? declaredContentType) =>
        new(
            $"El contenido del archivo no corresponde al tipo declarado ({declaredContentType ?? "sin tipo"})."
        );

    private static FileContentType? DetectSignedType(ReadOnlySpan<byte> head) =>
        StartsWith(head, [0xFF, 0xD8, 0xFF]) ? FileContentType.ImageJpeg
        : StartsWith(head, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
            ? FileContentType.ImagePng
        : StartsWith(head, "GIF87a"u8) || StartsWith(head, "GIF89a"u8) ? FileContentType.ImageGif
        : IsWebp(head) ? FileContentType.ImageWebp
        : StartsWith(head, "%PDF-"u8) ? FileContentType.ApplicationPdf
        : null;

    // RIFF es un contenedor genérico (WAV, AVI, WebP): la firma real está en el offset 8.
    private static bool IsWebp(ReadOnlySpan<byte> head) =>
        StartsWith(head, "RIFF"u8) && head.Length >= 12 && head[8..12].SequenceEqual("WEBP"u8);

    private static SignatureFamily DetectFamily(ReadOnlySpan<byte> head) =>
        StartsWith(head, [0x50, 0x4B, 0x03, 0x04]) ? SignatureFamily.Zip
        : StartsWith(head, [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1]) ? SignatureFamily.Ole
        : SignatureFamily.None;

    private static SignatureFamily FamilyOf(FileContentType type) =>
        type switch
        {
            FileContentType.ApplicationDocx or FileContentType.ApplicationXlsx =>
                SignatureFamily.Zip,
            FileContentType.ApplicationDoc or FileContentType.ApplicationXls => SignatureFamily.Ole,
            _ => SignatureFamily.None,
        };

    /// <summary>
    /// Estructural, no semántico: tras el BOM y los espacios, un XML empieza con <c>&lt;</c>.
    /// Descarta un binario renombrado; no dice nada sobre lo que el XML contiene.
    /// </summary>
    private static bool LooksLikeXml(ReadOnlySpan<byte> head)
    {
        var rest = SkipUtf8Bom(head);
        var i = 0;
        while (i < rest.Length && rest[i] is 0x20 or 0x09 or 0x0A or 0x0D)
            i++;

        return i < rest.Length && rest[i] == (byte)'<';
    }

    /// <summary>
    /// Un NUL en los primeros bytes delata binario. Se exceptúan los BOM UTF-16, donde los NUL
    /// son parte de la codificación de un archivo de texto legítimo.
    /// </summary>
    private static bool LooksLikeText(ReadOnlySpan<byte> head)
    {
        if (StartsWith(head, [0xFF, 0xFE]) || StartsWith(head, [0xFE, 0xFF]))
            return true;

        return head.IndexOf((byte)0x00) < 0;
    }

    private static ReadOnlySpan<byte> SkipUtf8Bom(ReadOnlySpan<byte> head) =>
        StartsWith(head, [0xEF, 0xBB, 0xBF]) ? head[3..] : head;

    private static bool StartsWith(ReadOnlySpan<byte> head, ReadOnlySpan<byte> signature) =>
        head.Length >= signature.Length && head[..signature.Length].SequenceEqual(signature);
}
