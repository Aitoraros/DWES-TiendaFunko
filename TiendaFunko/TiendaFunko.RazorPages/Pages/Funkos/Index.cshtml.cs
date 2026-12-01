using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Pages.Funkos;

public class IndexModel(IFunkoService service) : PageModel {

    public IReadOnlyList<ResponseFunkoDto> Funkos { get; private set; } = [];
    
    public async Task OnGetAsync()
    {
        var result = await service.GetAllAsync();
        Funkos = result.IsSuccess ? result.Value : [];
    }

    public async Task<IActionResult> OnPostEliminarAsync(long id)
    {
        await service.DeleteAsync(id);
        return RedirectToPage();
    }
    
}