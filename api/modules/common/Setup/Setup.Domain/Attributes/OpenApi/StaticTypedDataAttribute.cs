namespace Setup.Domain.Attributes;

/// <summary>
/// Marca un builder estático <c>Build()</c> cuyo resultado se materializa como módulo
/// TypeScript <c>export const NAME = … as const</c> en <c>wwwroot/{FileName}</c>.
/// Alineado a <c>docs/Setup</c> (pipeline tipado hacia el frontend).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class StaticTypedDataAttribute(string fileName) : Attribute
{
    /// <summary>Nombre del archivo TypeScript (relativo a <c>wwwroot/</c>).</summary>
    public string FileName { get; } = fileName;
}
