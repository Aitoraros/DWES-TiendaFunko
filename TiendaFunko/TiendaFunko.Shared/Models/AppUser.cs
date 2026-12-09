using Microsoft.AspNetCore.Identity;

namespace TiendaFunko.Shared.Models;

public class AppUser : IdentityUser<long> {
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}