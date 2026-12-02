using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Repositories.Categorias;
using TiendaFunko.Shared.Repositories.Proveedores;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Pages.Funkos;

public class EditarModel(
    IFunkoService service,
    ICategoriaRepository categoriaRepository,
    IProveedorRepository proveedorRepository) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public long Id { get; set; }

    [BindProperty, Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [BindProperty, Required(ErrorMessage = "El precio es obligatorio."), Range(0.01, 999999.99)]
    public decimal Precio { get; set; }

    [BindProperty, Required(ErrorMessage = "El stock es obligatorio."), Range(0, int.MaxValue)]
    public int Stock { get; set; }

    [BindProperty, Required(ErrorMessage = "La categoría es obligatoria.")]
    public string CategoriaId { get; set; } = string.Empty;

    [BindProperty, Required(ErrorMessage = "El proveedor es obligatorio.")]
    public string ProveedorId { get; set; } = string.Empty;

    [BindProperty, MaxLength(500)]
    public string? Imagen { get; set; }

    public SelectList Categorias { get; private set; } = default!;
    public SelectList Proveedores { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync()
    {
        var result = await service.GetByIdAsync(Id);
        if (result.IsFailure)
        {
            return RedirectToPage("/Funkos/Index");
        }

        var funko = result.Value;
        Nombre = funko.Nombre;
        Precio = funko.Precio;
        Stock = funko.Stock;
        CategoriaId = funko.ResponseCategoria.Id;
        ProveedorId = funko.ResponseProveedor.Id;
        Imagen = funko.Imagen;

        await CargarListasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await CargarListasAsync();
            return Page();
        }

        var dto = new UpdateFunkoDto(Nombre, Precio, Stock, CategoriaId, ProveedorId, Imagen);
        var result = await service.UpdateAsync(Id, dto);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error.Message);
            await CargarListasAsync();
            return Page();
        }

        return RedirectToPage("/Funkos/Index");
    }

    private async Task CargarListasAsync()
    {
        var categorias = await categoriaRepository.GetAllAsync();
        Categorias = new SelectList(categorias, "Id", "Nombre", CategoriaId);

        var proveedores = await proveedorRepository.GetAllAsync();
        Proveedores = new SelectList(proveedores, "Id", "Nombre", ProveedorId);
    }
}
