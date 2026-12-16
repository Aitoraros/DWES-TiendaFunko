using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TiendaFunko.Pages;

[AllowAnonymous]
public class IdiomaModel : PageModel
{
    private static readonly HashSet<string> CulturasSoportadas =
        new(StringComparer.OrdinalIgnoreCase) { "es-ES", "en-US", "eu-ES" };

    public IActionResult OnGet(string? lang, string? returnUrl = null)
    {
        var codigo = !string.IsNullOrWhiteSpace(lang) && CulturasSoportadas.Contains(lang)
            ? lang
            : "es-ES";

        var cultura = new CultureInfo(codigo);

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(cultura)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Funkos/Index");
    }
}