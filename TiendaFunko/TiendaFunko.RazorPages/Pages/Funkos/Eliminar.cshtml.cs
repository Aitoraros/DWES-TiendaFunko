using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Services.Funkos;
using TiendaFunko.Shared.Security;

namespace TiendaFunko.Pages.Funkos;

[Authorize(Roles = Roles.Admin)]
public class EliminarModel(IFunkoService service) : PageModel
{
    public ResponseFunkoDto Funko { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var result = await service.GetByIdAsync(id);
        if (result.IsFailure)
        {
            return RedirectToPage("/Funkos/Index");
        }

        Funko = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        // Borrado lógico: la imagen se conserva para que el funko pueda restaurarse intacto.
        var eliminado = await service.DeleteAsync(id);

        if (eliminado.IsSuccess)
        {
            TempData["Mensaje"] = "Funko eliminado correctamente.";
        }

        return RedirectToPage("/Funkos/Index");
    }
}
