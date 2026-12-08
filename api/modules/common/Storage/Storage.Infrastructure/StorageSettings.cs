using System.ComponentModel.DataAnnotations;

namespace Storage.Infrastructure;

/// <summary>
/// Configuración para el servicio de almacenamiento.
/// Necesaria para conectarse a Cloudflare R2 u otro proveedor compatible con S3.
/// </summary>
public class StorageSettings
{
    public const string SectionName = "StorageSettings";

    [Required]
    public string AccountId { get; set; } = string.Empty;

    [Required]
    public string AccessKeyId { get; set; } = string.Empty;

    [Required]
    public string SecretAccessKey { get; set; } = string.Empty;

    [Required]
    public string BucketName { get; set; } = string.Empty;

    public string Region { get; set; } = "auto";

    /// <summary>
    /// URL pública base del bucket (dominio r2.dev o dominio personalizado).
    /// Ejemplo: https://pub-abc123.r2.dev
    /// La URL final del archivo será: {PublicUrl}/{key}
    /// <para>
    /// <b>Divergencia deliberada con el base-backend-template</b>, donde este campo es opcional:
    /// allá un bucket privado sin dominio público es un modo soportado. Acá no lo es —
    /// <c>TourImage</c> exige URL para renderizar la galería—, así que un despliegue sin
    /// <c>PublicUrl</c> es un error de configuración y conviene que corte el arranque
    /// nombrándolo. No sincronizar con el template al portar arreglos de Storage.
    /// </para>
    /// </summary>
    [Required]
    public string PublicUrl { get; set; } = string.Empty;
}
