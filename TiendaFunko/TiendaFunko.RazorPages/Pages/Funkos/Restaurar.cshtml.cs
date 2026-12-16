using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Security;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Pages.Funkos;

[Authorize(Roles = Roles.Admin)]
public class RestaurarModel(IFunkoService service) : PageModel
{
    public IReadOnlyList<ResponseFunkoDto> FunkosEliminados { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var result = await service.GetDeletedAsync();
        FunkosEliminados = result.IsSuccess ? result.Value : [];
    }

    public async Task<IActionResult> OnPostRestaurarAsync(long id)
    {
        var restaurado = await service.RestoreAsync(id);

        if (restaurado.IsSuccess)
        {
            TempData["Mensaje"] = "Funko restaurado correctamente.";
        }
        else
        {
            TempData["Error"] = restaurado.Error.Message;
        }

        return RedirectToPage();
    }
}
