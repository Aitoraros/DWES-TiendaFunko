using Microsoft.AspNetCore.Mvc;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Errors.Common;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class FunkoController(IFunkoService funkoService) : ControllerBase
{
    /// <summary>
    /// Obtiene la lista de Funkos del catálogo.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ResponseFunkoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await funkoService.GetAllAsync();
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Obtiene un Funko específico por su identificador único.
    /// </summary>
    /// <param name="id">Identificador numérico del Funko</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ResponseFunkoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await funkoService.GetByIdAsync(id);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Registra una visita al Funko y devuelve sus datos actualizados.
    /// </summary>
    /// <param name="id">Identificador numérico del Funko</param>
    [HttpPost("{id:long}/visita")]
    [ProducesResponseType(typeof(ResponseFunkoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegisterVisit(long id)
    {
        var result = await funkoService.RegisterVisitAsync(id);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Crea un nuevo Funko en el catálogo.
    /// </summary>
    /// <param name="dto">Datos para la creación del Funko</param>
    [HttpPost]
    [ProducesResponseType(typeof(ResponseFunkoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateFunkoDto dto)
    {
        var result = await funkoService.AddAsync(dto);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Actualiza los datos de un Funko existente.
    /// </summary>
    /// <param name="id">Identificador del Funko a actualizar</param>
    /// <param name="dto">Nuevos datos del Funko</param>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ResponseFunkoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateFunkoDto dto)
    {
        var result = await funkoService.UpdateAsync(id, dto);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Obtiene la lista de Funkos eliminados (borrado lógico) del catálogo.
    /// </summary>
    [HttpGet("eliminados")]
    [ProducesResponseType(typeof(IReadOnlyList<ResponseFunkoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeleted()
    {
        var result = await funkoService.GetDeletedAsync();
        return result.IsSuccess
            ? Ok(result.Value)
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Restaura un Funko eliminado: vuelve al catálogo conservando su stock (1 si estaba a 0).
    /// </summary>
    /// <param name="id">Identificador del Funko a restaurar</param>
    [HttpPost("{id:long}/restaurar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(long id)
    {
        var result = await funkoService.RestoreAsync(id);
        return result.IsSuccess
            ? NoContent()
            : result.Error.ToHttpResult();
    }

    /// <summary>
    /// Elimina (borrado lógico) un Funko del catálogo.
    /// </summary>
    /// <param name="id">Identificador del Funko a eliminar</param>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await funkoService.DeleteAsync(id);
        return result.IsSuccess
            ? NoContent()
            : result.Error.ToHttpResult();
    }
}
