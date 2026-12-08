using Setup.Domain.Attributes;
using Storage.Domain.ApiSchemas;
using Storage.Domain.Enums;

namespace Storage.Application.ApiSchemas;

/// <summary>
/// Proyecta cada miembro de <see cref="FileContentType"/> a su entrada del catálogo
/// (MIME → extensión canónica y nombre del miembro).
/// </summary>
[StaticOpenApiData]
public static class FileContentTypesCatalogBuilder
{
    public static FileContentTypesCatalog Build()
    {
        var entries = new Dictionary<string, FileContentTypeDescriptor>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var type in Enum.GetValues<FileContentType>())
        {
            entries[type.ToMimeType()] = new FileContentTypeDescriptor
            {
                Extension = type.ToExtension(),
                EnumName = type.ToString(),
            };
        }

        return new FileContentTypesCatalog { Entries = entries };
    }
}
