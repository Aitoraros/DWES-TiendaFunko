using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CSharpFunctionalExtensions;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Errors.Common;
using TiendaFunko.Shared.Errors.Models;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Services;

/// <summary>
/// Implementación de IFunkoService que consume la API REST (TiendaFunko.Api)
/// en lugar de llamar a los servicios directamente.
/// </summary>
public class FunkoApiService(HttpClient http) : IFunkoService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<Result<IReadOnlyList<ResponseFunkoDto>, DomainError>> GetAllAsync()
    {
        var sent = await SendAsync(() => http.GetAsync("api/funko"));
        if (sent.IsFailure)
        {
            return Result.Failure<IReadOnlyList<ResponseFunkoDto>, DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (!response.IsSuccessStatusCode)
        {
            return await ToErrorAsync<IReadOnlyList<ResponseFunkoDto>>(response);
        }

        var funkos = await response.Content.ReadFromJsonAsync<List<ResponseFunkoDto>>(JsonOptions);
        return Result.Success<IReadOnlyList<ResponseFunkoDto>, DomainError>(funkos ?? []);
    }

    public async Task<Result<ResponseFunkoDto, DomainError>> GetByIdAsync(long id)
    {
        var sent = await SendAsync(() => http.GetAsync($"api/funko/{id}"));
        if (sent.IsFailure)
        {
            return Result.Failure<ResponseFunkoDto, DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (!response.IsSuccessStatusCode)
        {
            return await ToErrorAsync<ResponseFunkoDto>(response, id.ToString());
        }

        var funko = await response.Content.ReadFromJsonAsync<ResponseFunkoDto>(JsonOptions);
        return funko is null
            ? Result.Failure<ResponseFunkoDto, DomainError>(ModelErrors.NotFound(id.ToString()))
            : Result.Success<ResponseFunkoDto, DomainError>(funko);
    }

    public async Task<Result<ResponseFunkoDto, DomainError>> RegisterVisitAsync(long id)
    {
        var sent = await SendAsync(() => http.PostAsync($"api/funko/{id}/visita", null));
        if (sent.IsFailure)
        {
            return Result.Failure<ResponseFunkoDto, DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (!response.IsSuccessStatusCode)
        {
            return await ToErrorAsync<ResponseFunkoDto>(response, id.ToString());
        }

        var funko = await response.Content.ReadFromJsonAsync<ResponseFunkoDto>(JsonOptions);
        return funko is null
            ? Result.Failure<ResponseFunkoDto, DomainError>(ModelErrors.NotFound(id.ToString()))
            : Result.Success<ResponseFunkoDto, DomainError>(funko);
    }

    public async Task<Result<ResponseFunkoDto, DomainError>> GetByNameAsync(string nombre)
    {
        // la API no tiene endpoint por nombre: se filtra sobre el listado
        var all = await GetAllAsync();
        if (all.IsFailure)
        {
            return Result.Failure<ResponseFunkoDto, DomainError>(all.Error);
        }

        var funko = all.Value.FirstOrDefault(f =>
            string.Equals(f.Nombre.Trim(), nombre.Trim(), StringComparison.OrdinalIgnoreCase));

        return funko is null
            ? Result.Failure<ResponseFunkoDto, DomainError>(ModelErrors.NotFound(nombre))
            : Result.Success<ResponseFunkoDto, DomainError>(funko);
    }

    public async Task<Result<ResponseFunkoDto, DomainError>> AddAsync(CreateFunkoDto dto)
    {
        var sent = await SendAsync(() => http.PostAsJsonAsync("api/funko", dto));
        if (sent.IsFailure)
        {
            return Result.Failure<ResponseFunkoDto, DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (!response.IsSuccessStatusCode)
        {
            return await ToErrorAsync<ResponseFunkoDto>(response);
        }

        var funko = await response.Content.ReadFromJsonAsync<ResponseFunkoDto>(JsonOptions);
        return funko is null
            ? Result.Failure<ResponseFunkoDto, DomainError>(ModelErrors.Validation("La API no devolvió el funko creado."))
            : Result.Success<ResponseFunkoDto, DomainError>(funko);
    }

    public async Task<Result<ResponseFunkoDto, DomainError>> UpdateAsync(long id, UpdateFunkoDto dto)
    {
        var sent = await SendAsync(() => http.PutAsJsonAsync($"api/funko/{id}", dto));
        if (sent.IsFailure)
        {
            return Result.Failure<ResponseFunkoDto, DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (!response.IsSuccessStatusCode)
        {
            return await ToErrorAsync<ResponseFunkoDto>(response, id.ToString());
        }

        var funko = await response.Content.ReadFromJsonAsync<ResponseFunkoDto>(JsonOptions);
        return funko is null
            ? Result.Failure<ResponseFunkoDto, DomainError>(ModelErrors.NotFound(id.ToString()))
            : Result.Success<ResponseFunkoDto, DomainError>(funko);
    }

    public async Task<UnitResult<DomainError>> DeleteAsync(long id)
    {
        var sent = await SendAsync(() => http.DeleteAsync($"api/funko/{id}"));
        if (sent.IsFailure)
        {
            return UnitResult.Failure<DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return UnitResult.Success<DomainError>();
        }

        var error = await ReadErrorAsync(response, id.ToString());
        return UnitResult.Failure<DomainError>(error);
    }

    public async Task<Result<IReadOnlyList<ResponseFunkoDto>, DomainError>> GetDeletedAsync()
    {
        var sent = await SendAsync(() => http.GetAsync("api/funko/eliminados"));
        if (sent.IsFailure)
        {
            return Result.Failure<IReadOnlyList<ResponseFunkoDto>, DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (!response.IsSuccessStatusCode)
        {
            return await ToErrorAsync<IReadOnlyList<ResponseFunkoDto>>(response);
        }

        var funkos = await response.Content.ReadFromJsonAsync<List<ResponseFunkoDto>>(JsonOptions);
        return Result.Success<IReadOnlyList<ResponseFunkoDto>, DomainError>(funkos ?? []);
    }

    public async Task<UnitResult<DomainError>> RestoreAsync(long id)
    {
        var sent = await SendAsync(() => http.PostAsync($"api/funko/{id}/restaurar", null));
        if (sent.IsFailure)
        {
            return UnitResult.Failure<DomainError>(sent.Error);
        }

        var response = sent.Value;
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return UnitResult.Success<DomainError>();
        }

        var error = await ReadErrorAsync(response, id.ToString());
        return UnitResult.Failure<DomainError>(error);
    }

    /// <summary>
    /// Ejecuta la petición HTTP y traduce los fallos de conexión
    /// (API caída, timeout, etc.) a un DomainError en lugar de lanzar excepción.
    /// </summary>
    private async Task<Result<HttpResponseMessage, DomainError>> SendAsync(Func<Task<HttpResponseMessage>> request)
    {
        try
        {
            return Result.Success<HttpResponseMessage, DomainError>(await request());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Result.Failure<HttpResponseMessage, DomainError>(
                ModelErrors.Validation("No se puede conectar con la API. Comprueba que TiendaFunko.Api está en marcha."));
        }
    }

    private async Task<Result<T, DomainError>> ToErrorAsync<T>(HttpResponseMessage response, string? id = null)
    {
        var error = await ReadErrorAsync(response, id);
        return Result.Failure<T, DomainError>(error);
    }

    private static async Task<DomainError> ReadErrorAsync(HttpResponseMessage response, string? id = null)
    {
        var mensaje = "Error desconocido al comunicarse con la API.";
        try
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            if (body.TryGetProperty("mensaje", out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                mensaje = prop.GetString() ?? mensaje;
            }
        }
        catch
        {
            // si el cuerpo no es JSON nos quedamos con el mensaje por defecto
        }

        return response.StatusCode switch
        {
            HttpStatusCode.NotFound => ModelErrors.NotFound(id ?? mensaje),
            HttpStatusCode.Conflict => new ModelsError.FunkoAsociado(),
            _ => ModelErrors.Validation(mensaje)
        };
    }
}
