using System.Text.RegularExpressions;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;

namespace TiendaFunko.Shared.Storage;

public partial class CloudinaryImageStorage(Cloudinary cloudinary) : IFunkoImageStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB
    private const string Folder = "tiendafunko/funkos";

    public async Task<string> SaveAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidDataException(
                $"Formato de imagen no válido ({extension}). Usa jpg, jpeg, png, gif o webp.");

        if (file.Length > MaxBytes)
            throw new InvalidDataException("La imagen no puede superar los 5 MB.");

        await using var stream = file.OpenReadStream();
        var result = await cloudinary.UploadAsync(new ImageUploadParams
        {
            File = new FileDescription(Guid.NewGuid().ToString("N") + extension.ToLowerInvariant(), stream),
            Folder = Folder,
            UseFilename = false,
            UniqueFilename = true,
            Overwrite = false
        });

        if (result.Error is not null)
            throw new InvalidDataException($"No se pudo subir la imagen: {result.Error.Message}");

        return result.SecureUrl.ToString();
    }

    /// <summary>Borra la imagen en Cloudinary. Ignora URLs que no sean suyas (p. ej. la imagen por defecto).</summary>
    public void Delete(string? imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl)) return;
        if (!imageUrl.Contains("res.cloudinary.com", StringComparison.OrdinalIgnoreCase)) return;

        // .../image/upload/v1234567/tiendafunko/funkos/abc.png -> tiendafunko/funkos/abc
        var match = PublicIdRegex().Match(imageUrl);
        if (!match.Success) return;

        cloudinary.Destroy(new DeletionParams(match.Groups["id"].Value));
    }

    [GeneratedRegex(@"/upload/(?:v\d+/)?(?<id>.+?)(?:\.[A-Za-z0-9]+)?$")]
    private static partial Regex PublicIdRegex();
}