using Microsoft.AspNetCore.Http;
using Storage.Abstractions;

namespace Storage.Presentation;

/// <summary>
/// Helpers de conversión <see cref="IFormFile"/> → <see cref="StorageFileDto"/>.
/// Centraliza el ritual repetitivo de copiar el stream a <c>byte[]</c> y armar
/// el DTO con nombre + content-type + size, que aparecía duplicado en cada
/// controller que recibía uploads.
/// </summary>
public static class FormFileExtensions
{
    /// <summary>
    /// Convierte un <see cref="IFormFile"/> en <see cref="StorageFileDto"/>.
    /// Lee el contenido completo en memoria (apto para archivos chicos/medianos;
    /// para uploads muy grandes considerar un stream directo a storage).
    /// </summary>
    public static async Task<StorageFileDto> ToStorageDtoAsync(
        this IFormFile file,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(file);
        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        return new StorageFileDto(
            Buffer: ms.ToArray(),
            Filename: file.FileName,
            OriginalName: file.FileName,
            ContentType: file.ContentType,
            Size: file.Length
        );
    }

    /// <summary>
    /// Convierte una colección de archivos en una lista de DTOs, preservando el
    /// orden. Útil para endpoints que aceptan <c>IFormFileCollection</c> via
    /// multipart y necesitan pasarlos al handler como lista plana.
    /// </summary>
    public static async Task<List<StorageFileDto>> ToStorageDtosAsync(
        this IFormFileCollection files,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(files);
        var result = new List<StorageFileDto>(files.Count);
        foreach (var file in files)
            result.Add(await file.ToStorageDtoAsync(ct));
        return result;
    }
}
