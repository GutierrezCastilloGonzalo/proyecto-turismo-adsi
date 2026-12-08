namespace Setup.Domain.Attributes;

/// <summary>
/// Marca un tipo para que aparezca en <c>components.schemas</c> del OpenAPI
/// aunque ningún endpoint lo retorne directamente.
///
/// <para>
/// Equivalente al <c>@ApiExtraModels()</c> de NestJS. Útil para tipos que el
/// back emite por canales fuera de un endpoint regular —
/// <c>LockedProblemDetails</c> (Setup.Presentation.ExceptionHandlers) es
/// el caso paradigmático: lo retorna el GlobalExceptionHandler en respuestas
/// de error, sin pasar por un controller. El front necesita el schema para
/// consumir esos errores type-safe (SSOT).
/// </para>
/// <para>
/// Lo descubre <c>ExtraSchemasDocumentTransformer</c> al construir la
/// documentación, escaneando las assemblies registradas. Decorá la clase y
/// olvidate del resto — sin endpoints dummy ni configuración manual.
/// </para>
/// </summary>
[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Enum,
    AllowMultiple = false,
    Inherited = false
)]
public sealed class OpenApiExtraSchemaAttribute : Attribute { }
