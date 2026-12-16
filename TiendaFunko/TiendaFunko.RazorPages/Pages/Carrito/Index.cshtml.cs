using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Models.Cart;
using TiendaFunko.Shared.Security;
using TiendaFunko.Shared.Services.Cart;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Pages.Carrito;

/// <summary>
/// Página del carrito guardado en la sesión del navegador.
/// No hay base de datos detrás: el servicio escribe en la sesión de la petición y lo
/// que se escriba ahí muere cuando muere esa sesión. Los handlers de POST cierran con
/// el patrón Post-Redirect-Get y el mensaje viaja en TempData.
/// </summary>
/// <param name="carrito">Carrito en sesión.</param>
/// <param name="servicio">Catálogo: sirve para mirar si el funko existe antes de añadirlo.</param>
public class IndexModel(ICartService carrito, IFunkoService servicio) : PageModel
{
    /// <summary>Líneas que hay ahora en la sesión.</summary>
    public IReadOnlyList<CartLine> Lineas { get; private set; } = [];

    /// <summary>True si quien mira no tiene rol de usuario (anónimo o admin): la página le pide iniciar sesión.</summary>
    public bool RequiereLogin { get; private set; }

    /// <summary>
    /// Pinta el carrito con las líneas de la sesión. El anónimo puede entrar
    /// (sin [Authorize]) pero no ve líneas: la vista le muestra el aviso de login.
    /// </summary>
    public void OnGet()
    {
        RequiereLogin = !User.IsInRole(Roles.User);
        Lineas = RequiereLogin ? [] : carrito.GetLines();
    }

    /// <summary>Solo el rol User puede tocar el carrito; el resto vuelve a la página con aviso.</summary>
    private IActionResult? ExigirUsuario()
    {
        if (User.IsInRole(Roles.User)) return null;
        TempData["Error"] = "Inicia sesión para usar el carrito.";
        return RedirectToPage();
    }

    /// <summary>
    /// Añade una unidad del funko. En el formulario solo viaja el identificador:
    /// el precio lo manda el servidor, que es quien lo lee del catálogo.
    /// El nombre del handler es el valor de asp-page-handler en la vista.
    /// </summary>
    /// <param name="id">Identificador del funko que se añade.</param>
    /// <param name="returnUrl">URL local a la que volver tras añadir (la página desde la que se envió el formulario).</param>
    /// <returns>Redirect a la página de origen con el aviso en TempData.</returns>
    public async Task<IActionResult> OnPostAnadirAsync(long id, string? returnUrl)
    {
        if (ExigirUsuario() is { } noAutorizado) return noAutorizado;

        var destino = string.IsNullOrWhiteSpace(returnUrl) ? "/funkos" : returnUrl;

        var result = await servicio.GetByIdAsync(id);
        if (result.IsFailure)
        {
            TempData["Error"] = "El funko que intentabas añadir ya no existe";
            return LocalRedirect(destino);
        }

        var funko = result.Value;
        var enCarrito = carrito.GetLines().FirstOrDefault(l => l.FunkoId == funko.Id)?.Cantidad ?? 0;
        if (enCarrito + 1 > funko.Stock)
        {
            TempData["Error"] = $"\"{funko.Nombre}\" solo tiene {funko.Stock} unidades en stock";
            return LocalRedirect(destino);
        }

        var linea = carrito.Add(funko);
        TempData["Mensaje"] = $"\"{linea.Nombre}\" se ha añadido al carrito";
        return LocalRedirect(destino);
    }

    /// <summary>
    /// Compra el carrito entero: por cada línea descuenta del catálogo las unidades
    /// que hay en el carrito. Si a un funko se le queda el stock a cero se borra
    /// del catálogo (la API hace borrado lógico); si le queda stock se actualiza.
    /// Las líneas compradas se quitan del carrito; si alguna falla se avisa pero
    /// el resto se procesa igual.
    /// </summary>
    /// <returns>Redirect al carrito con el resumen en TempData.</returns>
    public async Task<IActionResult> OnPostComprarAsync()
    {
        if (ExigirUsuario() is { } noAutorizado) return noAutorizado;

        var lineas = carrito.GetLines();
        var compradas = 0;
        var fallos = new List<string>();

        foreach (var linea in lineas)
        {
            var result = await servicio.GetByIdAsync(linea.FunkoId);
            if (result.IsFailure)
            {
                fallos.Add(linea.Nombre);
                continue;
            }

            var funko = result.Value;
            var nuevoStock = funko.Stock - linea.Cantidad;
            if (nuevoStock < 0)
            {
                fallos.Add($"{linea.Nombre} (solo quedan {funko.Stock})");
                continue;
            }

            var ok = nuevoStock == 0
                ? (await servicio.DeleteAsync(funko.Id)).IsSuccess
                : (await servicio.UpdateAsync(funko.Id, new UpdateFunkoDto(
                    funko.Nombre, funko.Precio, nuevoStock,
                    funko.ResponseCategoria.Id, funko.ResponseProveedor.Id,
                    funko.Imagen))).IsSuccess;

            if (ok)
            {
                carrito.Remove(linea.FunkoId);
                compradas++;
            }
            else
            {
                fallos.Add(linea.Nombre);
            }
        }

        if (compradas > 0)
        {
            TempData["Mensaje"] = $"Has comprado {compradas} {(compradas == 1 ? "funko" : "funkos")}";
        }
        if (fallos.Count > 0)
        {
            TempData["Error"] = $"No se pudo comprar: {string.Join(", ", fallos)}";
        }

        return RedirectToPage();
    }

    /// <summary>
    /// Quita la línea entera del funko indicado.
    /// </summary>
    /// <param name="id">Identificador del funko que se quita.</param>
    /// <returns>Redirect al carrito con el aviso en TempData.</returns>
    public IActionResult OnPostQuitarAsync(long id)
    {
        if (ExigirUsuario() is { } noAutorizado) return noAutorizado;

        var quitada = carrito.Remove(id);

        TempData[quitada ? "Mensaje" : "Error"] = quitada
            ? "Funko retirado del carrito"
            : "Ese funko ya no estaba en el carrito";

        return RedirectToPage();
    }

    /// <summary>
    /// Vacía el carrito entero: borra la clave de la sesión.
    /// </summary>
    /// <returns>Redirect al carrito con el aviso en TempData.</returns>
    public IActionResult OnPostVaciarAsync()
    {
        if (ExigirUsuario() is { } noAutorizado) return noAutorizado;

        carrito.Clear();
        TempData["Mensaje"] = "Carrito vaciado";
        return RedirectToPage();
    }
}
