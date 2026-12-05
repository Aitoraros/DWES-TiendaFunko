using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Services.Funkos;
using TiendaFunko.Shared.Storage;

namespace TiendaFunko.Pages.Funkos;

public class EliminarModel(IFunkoService service, FunkoImageStorage imageStorage) : PageModel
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
        var funko = await service.GetByIdAsync(id);
        var eliminado = await service.DeleteAsync(id);

        if (eliminado.IsSuccess && funko.IsSuccess)
        {
            imageStorage.Delete(funko.Value.Imagen);
            TempData["Mensaje"] = "Funko eliminado correctamente.";
        }

        return RedirectToPage("/Funkos/Index");
    }
}
