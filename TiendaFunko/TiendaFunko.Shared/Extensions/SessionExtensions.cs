using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace TiendaFunko.Shared.Extensions;

/// <summary>
/// Serialización JSON de objetos en la sesión: un solo objeto, un solo paso de ida y vuelta.
/// </summary>
public static class SessionExtensions
{
    /// <summary>Lee y deserializa el objeto guardado en la clave de sesión.</summary>
    public static T? GetJson<T>(this ISession session, string key)
    {
        var json = session.GetString(key);
        return json is null ? default : JsonSerializer.Deserialize<T>(json);
    }

    /// <summary>Serializa el objeto y lo guarda en la clave de sesión.</summary>
    public static void SetJson<T>(this ISession session, string key, T value)
    {
        session.SetString(key, JsonSerializer.Serialize(value));
    }
}
