using Microsoft.AspNetCore.Http;

namespace TiendaFunko.Shared.Storage;

public interface IFunkoImageStorage
{
    Task<string> SaveAsync(IFormFile file);
    void Delete(string? imageUrl);
}