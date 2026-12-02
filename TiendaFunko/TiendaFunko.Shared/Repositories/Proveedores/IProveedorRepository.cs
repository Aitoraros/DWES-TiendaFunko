using TiendaFunko.Shared.Models;

namespace TiendaFunko.Shared.Repositories.Proveedores;

/// <summary>
/// interfaz para proveedor repository
/// </summary>
public interface IProveedorRepository {
    Task<IReadOnlyList<Proveedor>> GetAllAsync();
    Task<Proveedor?> GetByIdAsync(string id);
}