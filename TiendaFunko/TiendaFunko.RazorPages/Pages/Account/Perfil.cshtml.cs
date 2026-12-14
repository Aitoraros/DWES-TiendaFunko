using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TiendaFunko.Shared.Models;

namespace TiendaFunko.Pages.Account;

public class PerfilModel(UserManager<AppUser> userManager) : PageModel
{
    public AppUser? Usuario { get; private set; }
    public string Rol { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        Usuario = await userManager.GetUserAsync(User);
        if (Usuario == null)
        {
            return RedirectToPage("/Account/Login");
        }

        var roles = await userManager.GetRolesAsync(Usuario);
        Rol = roles.FirstOrDefault() ?? string.Empty;

        return Page();
    }
}
