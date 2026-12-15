using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Extensions;
using TiendaFunko.Shared.Models.Cart;

namespace TiendaFunko.Shared.Services.Cart;

/// <summary>
/// Carrito sobre <c>ISession</c>, con una clave por usuario.
/// La sesión es del navegador, no de la persona: si dos usuarios entran desde el
/// mismo navegador compartirían la clave "Carrito" y verían el mismo carrito.
/// Por eso la clave real es "Carrito:{id del usuario}", así cada cuenta tiene
/// el suyo aunque compartan sesión.
/// La sesión se pide al contexto HTTP (HttpContext.Session), igual que en las páginas,
/// y el contenido viaja serializado con los métodos SetJson y GetJson:
/// un solo objeto, un solo paso de ida y vuelta.
/// </summary>
/// <param name="accessor">Acceso al contexto HTTP de la petición en curso.</param>
public class CartService(IHttpContextAccessor accessor) : ICartService
{
    /// <summary>
    /// Clave de la sesión donde vive la lista de líneas de ESTE usuario.
    /// Sin sesión iniciada se usa "anon": el carrito anónimo no se mezcla con el de nadie.
    /// </summary>
    private string CartKey => $"Carrito:{UserId}";

    /// <summary>Identificador del usuario logueado, o "anon" si no hay sesión.</summary>
    private string UserId =>
        accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anon";

    /// <summary>
    /// La sesión de la petición en curso. Sin HttpContext no hay carrito: este servicio
    /// solo funciona dentro de una petición con el middleware de sesión configurado.
    /// </summary>
    private ISession Session => accessor.HttpContext?.Session
        ?? throw new InvalidOperationException(
            "No hay HttpContext disponible: el carrito solo existe dentro de una petición con sesión.");

    /// <inheritdoc />
    public IReadOnlyList<CartLine> GetLines() =>
        Session.GetJson<List<CartLine>>(CartKey) ?? [];

    /// <inheritdoc />
    public CartLine Add(ResponseFunkoDto funko)
    {
        var lineas = GetLines().ToList();
        var existente = lineas.FirstOrDefault(l => l.FunkoId == funko.Id);

        CartLine linea;
        if (existente is null)
        {
            linea = new CartLine(funko.Id, funko.Nombre, funko.Precio, 1);
            lineas.Add(linea);
        }
        else
        {
            // Mismo funko: se sube la cantidad en lugar de repetir la línea.
            linea = existente with { Cantidad = existente.Cantidad + 1 };
            lineas[lineas.IndexOf(existente)] = linea;
        }

        Session.SetJson(CartKey, lineas);
        return linea;
    }

    /// <inheritdoc />
    public bool Remove(long funkoId)
    {
        var lineas = GetLines().ToList();
        var quitada = lineas.RemoveAll(l => l.FunkoId == funkoId) > 0;

        if (quitada)
        {
            Session.SetJson(CartKey, lineas);
        }

        return quitada;
    }

    /// <inheritdoc />
    public void Clear() => Session.Remove(CartKey);

    /// <inheritdoc />
    public int TotalUnits => GetLines().Sum(l => l.Cantidad);
}
