using TiendaFunko.Shared.Models;

namespace TiendaFunko.Shared.Repositories;

public interface IFunkosRepository : ICrudRepository<Funko, long> {
    Task<Funko?> IncrementVisitsAsync(long id);
    Task<IReadOnlyList<Funko>> GetDeletedAsync();
    Task<Funko?> RestoreAsync(long id);
}