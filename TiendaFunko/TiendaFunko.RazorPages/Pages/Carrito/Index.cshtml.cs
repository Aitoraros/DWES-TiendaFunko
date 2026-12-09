using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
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
[Authorize(Roles = Roles.User)]
public class IndexModel(ICartService carrito, IFunkoService servicio) : PageModel
{
    /// <summary>Líneas que hay ahora en la sesión.</summary>
    public IReadOnlyList<CartLine> Lineas { get; private set; } = [];

    /// <summary>
    /// Pinta el carrito con las líneas de la sesión.
    /// </summary>
    public void OnGet() => Lineas = carrito.GetLines();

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
        var destino = string.IsNullOrWhiteSpace(returnUrl) ? "/funkos" : returnUrl;

        var result = await servicio.GetByIdAsync(id);
        if (result.IsFailure)
        {
            TempData["Error"] = "El funko que intentabas añadir ya no existe";
            return LocalRedirect(destino);
        }

        var linea = carrito.Add(result.Value);
        TempData["Mensaje"] = $"\"{linea.Nombre}\" se ha añadido al carrito";
        return LocalRedirect(destino);
    }

    /// <summary>
    /// Quita la línea entera del funko indicado.
    /// </summary>
    /// <param name="id">Identificador del funko que se quita.</param>
    /// <returns>Redirect al carrito con el aviso en TempData.</returns>
    public IActionResult OnPostQuitarAsync(long id)
    {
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
        carrito.Clear();
        TempData["Mensaje"] = "Carrito vaciado";
        return RedirectToPage();
    }
}
