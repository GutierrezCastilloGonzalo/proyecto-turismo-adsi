namespace Setup.Domain.Attributes;

/// <summary>
/// Marca una clase que expone un <c>Build()</c> público y estático cuyo resultado se publica al
/// frontend como dato estático. Lo recoge <c>StaticDataPool</c> del host, que lo sirve en
/// <c>GET /static-data.json</c> bajo una clave igual al nombre del tipo que <c>Build()</c>
/// devuelve.
/// <para>
/// En el base-backend-template el equivalente lo materializa un <c>IHostedService</c> en
/// <c>wwwroot/</c>, y <c>FileName</c> permite mandar un builder a un archivo dedicado en vez del
/// pool. Acá no hay <c>wwwroot</c> y todo va al pool; la propiedad se conserva para no divergir de
/// la firma de allá.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class StaticOpenApiDataAttribute : Attribute
{
    public StaticOpenApiDataAttribute() { }

    public StaticOpenApiDataAttribute(string fileName) => FileName = fileName;

    public string? FileName { get; }
}
