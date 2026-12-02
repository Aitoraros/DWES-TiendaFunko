using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace TiendaFunko.Shared.Storage;

/// <summary>
/// Guarda las imágenes subidas de los funkos en la carpeta Storage/funkos
/// de este proyecto y devuelve la ruta pública /storage/funkos/{archivo}
/// que se persiste en la API.
/// </summary>
public class FunkoImageStorage(IWebHostEnvironment env)
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    /// <summary>URL pública bajo la que se sirven los ficheros (RequestPath del StaticFileOptions).</summary>
    public const string PublicBasePath = "/storage/funkos";

    private string StorageDir => Path.GetFullPath(Path.Combine(
        env.ContentRootPath, "..", "TiendaFunko.Shared", "Storage", "funkos"));

    /// <summary>
    /// Valida y guarda el archivo. Devuelve la ruta pública (p. ej. /storage/funkos/abc.png).
    /// Lanza InvalidDataException si el archivo no es válido.
    /// </summary>
    public async Task<string> SaveAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidDataException(
                $"Formato de imagen no válido ({extension}). Usa jpg, jpeg, png, gif o webp.");
        }

        if (file.Length > MaxBytes)
        {
            throw new InvalidDataException("La imagen no puede superar los 5 MB.");
        }

        Directory.CreateDirectory(StorageDir);
        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(StorageDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        await file.CopyToAsync(stream);

        return $"{PublicBasePath}/{fileName}";
    }

    /// <summary>Borra el fichero físico si la URL apunta a nuestro storage. Ignora URLs externas.</summary>
    public void Delete(string? imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith(PublicBasePath + "/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(imageUrl);
        var fullPath = Path.Combine(StorageDir, fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
