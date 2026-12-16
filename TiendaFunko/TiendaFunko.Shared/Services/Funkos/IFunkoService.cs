using CSharpFunctionalExtensions;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Errors.Common;

namespace TiendaFunko.Shared.Services.Funkos;

public interface IFunkoService : ICrudService<ResponseFunkoDto, CreateFunkoDto, UpdateFunkoDto, long> {
    Task<Result<ResponseFunkoDto, DomainError>> RegisterVisitAsync(long id);
    Task<Result<IReadOnlyList<ResponseFunkoDto>, DomainError>> GetDeletedAsync();
    Task<UnitResult<DomainError>> RestoreAsync(long id);
}