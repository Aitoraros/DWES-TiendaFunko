using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace TiendaFunko.Shared.Storage;

public class FunkoImageStorage(IWebHostEnvironment env)
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    /// <summary>URL pública bajo la que se sirven los ficheros nuevos.</summary>
    public const string PublicBasePath = "/images/funkos";

    /// <summary>URL pública antigua (/storage/funkos/...), solo para borrar ficheros legacy.</summary>
    private const string LegacyPublicBasePath = "/storage/funkos";

    private string StorageDir => Path.GetFullPath(Path.Combine(
        env.WebRootPath, "images", "funkos"));

    private string LegacyStorageDir => Path.GetFullPath(Path.Combine(
        env.ContentRootPath, "..", "TiendaFunko.Shared", "Storage", "funkos"));
    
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

    /// <summary>
    /// Borra el fichero físico si la URL apunta a nuestro storage (ruta nueva o legacy).
    /// Ignora URLs externas y la imagen por defecto.
    /// </summary>
    public void Delete(string? imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl))
        {
            return;
        }

        string? fullPath = null;
        if (imageUrl.StartsWith(PublicBasePath + "/", StringComparison.OrdinalIgnoreCase))
        {
            fullPath = Path.Combine(StorageDir, Path.GetFileName(imageUrl));
        }
        else if (imageUrl.StartsWith(LegacyPublicBasePath + "/", StringComparison.OrdinalIgnoreCase))
        {
            fullPath = Path.Combine(LegacyStorageDir, Path.GetFileName(imageUrl));
        }

        if (fullPath is not null && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
