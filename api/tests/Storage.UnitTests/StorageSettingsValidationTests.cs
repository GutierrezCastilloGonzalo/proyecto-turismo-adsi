using System.ComponentModel.DataAnnotations;
using Storage.Infrastructure;
using Xunit;

namespace Storage.UnitTests;

/// <summary>
/// Las anotaciones de <see cref="StorageSettings"/>. <c>AddStorageInfrastructure</c> registra
/// estas opciones con <c>ValidateDataAnnotations().ValidateOnStart()</c>, así que un campo
/// faltante corta el arranque nombrándolo en vez de dejar que la app bootee y muera en el primer
/// upload con un error del SDK de AWS.
/// <para>
/// Adaptado del base-backend-template: allá <c>PublicUrl</c> es opcional a propósito, acá es
/// obligatorio también a propósito. Ese test es el que fija la divergencia por escrito.
/// </para>
/// </summary>
public class StorageSettingsValidationTests
{
    private static List<string> CamposInvalidos(StorageSettings settings)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(
            settings,
            new ValidationContext(settings),
            resultados,
            validateAllProperties: true
        );
        return [.. resultados.SelectMany(r => r.MemberNames).Order(StringComparer.Ordinal)];
    }

    private static StorageSettings Completa =>
        new()
        {
            AccountId = "cuenta",
            AccessKeyId = "llave",
            SecretAccessKey = "secreto",
            BucketName = "bucket",
            PublicUrl = "https://pub-abc123.r2.dev",
        };

    [Fact]
    public void Una_config_vacia_reporta_los_campos_sin_los_que_no_se_puede_subir_nada()
    {
        Assert.Equal(
            ["AccessKeyId", "AccountId", "BucketName", "PublicUrl", "SecretAccessKey"],
            CamposInvalidos(new StorageSettings())
        );
    }

    [Fact]
    public void PublicUrl_es_obligatorio_en_este_proyecto_porque_TourImage_exige_URL()
    {
        // Divergencia deliberada con el template, donde un bucket privado sin dominio público es
        // un modo soportado. Acá la galería de tours renderiza `TourImage.Url`: un despliegue sin
        // PublicUrl no es un modo, es un error de configuración, y conviene que corte el arranque.
        var settings = Completa;
        settings.PublicUrl = string.Empty;

        Assert.Equal(["PublicUrl"], CamposInvalidos(settings));
    }

    [Fact]
    public void Region_no_es_obligatoria_y_su_default_alcanza()
    {
        // Dos cosas distintas: que traiga default, y que ese default satisfaga la validación.
        // Sólo la segunda es la que hace que un despliegue sin Region arranque.
        var settings = Completa;
        settings.Region = string.Empty;

        Assert.Equal("auto", new StorageSettings().Region);
        Assert.Empty(CamposInvalidos(settings));
    }
}
