using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Storage;
using TiendaFunko.Shared.Repositories.Categorias;
using TiendaFunko.Shared.Repositories.Proveedores;
using TiendaFunko.Shared.Services.Funkos;
using TiendaFunko.Shared.Security;

namespace TiendaFunko.Pages.Funkos;

[Authorize(Roles = Roles.Admin)]
public class CrearModel(
    IFunkoService service,
    ICategoriaRepository categoriaRepository,
    IProveedorRepository proveedorRepository,
    IFunkoImageStorage imageStorage) : PageModel
{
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

    [BindProperty]
    public IFormFile? ImagenFile { get; set; }

    public SelectList Categorias { get; private set; } = default!;
    public SelectList Proveedores { get; private set; } = default!;

    public async Task OnGetAsync()
    {
        await CargarListasAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await CargarListasAsync();
            return Page();
        }

        if (ImagenFile is { Length: > 0 })
        {
            try
            {
                Imagen = await imageStorage.SaveAsync(ImagenFile);
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError(nameof(ImagenFile), ex.Message);
                await CargarListasAsync();
                return Page();
            }
        }
        else
        {
            Imagen = null;
        }

        var dto = new CreateFunkoDto(Nombre, Precio, Stock, CategoriaId, ProveedorId, Imagen);
        var result = await service.AddAsync(dto);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error.Message);
            await CargarListasAsync();
            return Page();
        }

        TempData["Mensaje"] = "Funko creado correctamente.";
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
