using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Pages.Funkos;

public class DetallesModel(IFunkoService service) : PageModel
{
    public ResponseFunkoDto Funko { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var result = await service.GetByIdAsync(id);
        if (result.IsFailure)
        {
            return NotFound();
        }

        Funko = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostEliminarAsync(long id)
    {
        await service.DeleteAsync(id);
        return RedirectToPage("/Funkos/Index");
    }
}
