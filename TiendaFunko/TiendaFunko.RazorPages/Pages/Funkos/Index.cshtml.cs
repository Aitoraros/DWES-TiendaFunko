using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Pages.Funkos;

public class IndexModel(IFunkoService service) : PageModel {

    public IReadOnlyList<ResponseFunkoDto> Funkos { get; private set; } = [];

    public string? CategoriaNombre { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Categoria { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    public async Task OnGetAsync()
    {
        var result = await service.GetAllAsync();
        var funkos = result.IsSuccess ? result.Value : (IReadOnlyList<ResponseFunkoDto>)[];

        if (!string.IsNullOrWhiteSpace(Categoria))
        {
            funkos = funkos
                .Where(f => string.Equals(f.ResponseCategoria.Nombre, Categoria, StringComparison.OrdinalIgnoreCase))
                .ToList();

            CategoriaNombre = funkos.FirstOrDefault()?.ResponseCategoria.Nombre ?? Categoria;
        }

        if (!string.IsNullOrWhiteSpace(Busqueda))
        {
            funkos = funkos
                .Where(f => f.Nombre.Contains(Busqueda.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        Funkos = funkos;
    }

    public async Task<IActionResult> OnPostEliminarAsync(long id)
    {
        await service.DeleteAsync(id);
        return RedirectToPage();
    }
    
}