using FluentAssertions;
using Microsoft.Playwright;

namespace TiendaFunko.Test.E2E.Account;

/// <summary>
/// Prueba grabada en vídeo del flujo de registro e inicio de sesión:
/// crea una cuenta nueva, inicia sesión automáticamente, añade un funko al
/// carrito y muestra el carrito. El vídeo queda en bin/.../videos/LoginFlujo.webm
/// para usarlo en la presentación.
/// </summary>
[TestFixture]
public class LoginVideoTests
{
    private const string Url = "http://localhost:5094";

    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    [SetUp]
    public async Task SetUp()
    {
        var videosDir = Path.Combine(AppContext.BaseDirectory, "videos");
        Directory.CreateDirectory(videosDir);

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        _context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            RecordVideoDir = videosDir,
            RecordVideoSize = new RecordVideoSize { Width = 1280, Height = 720 },
            ViewportSize = new ViewportSize { Width = 1280, Height = 720 }
        });
        _page = await _context.NewPageAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        var video = _page.Video;
        await _context.CloseAsync();   // cierra el contexto y cierra el vídeo
        await _browser.CloseAsync();
        _playwright.Dispose();

        if (video is not null)
        {
            var rutaTemporal = await video.PathAsync();
            var destino = Path.Combine(AppContext.BaseDirectory, "videos", "LoginFlujo.webm");
            File.Copy(rutaTemporal, destino, overwrite: true);
            TestContext.Progress.WriteLine($"Vídeo guardado en: {destino}");
        }
    }

    [Test]
    public async Task Registro_Login_AnadirAlCarrito_GrabaVideo()
    {
        var email = $"funko.e2e.{Guid.NewGuid():N}@test.dev";
        const string password = "Funko#2026!";

        // 1. Registro: el formulario crea la cuenta y cierra sesión automáticamente
        await _page.GotoAsync($"{Url}/Account/Registro");
        await _page.Locator("input[name='Input.Nombre']").FillAsync("Funko");
        await _page.Locator("input[name='Input.Apellidos']").FillAsync("E2E");
        await _page.Locator("input[name='Input.Email']").FillAsync(email);
        await _page.Locator("input[name='Input.Password']").FillAsync(password);
        await _page.Locator("input[name='Input.ConfirmPassword']").FillAsync(password);
        await Task.Delay(800); // pausa para que se vea en el vídeo
        await _page.GetByRole(AriaRole.Button, new() { Name = "Registrarse" }).ClickAsync();
        await _page.WaitForURLAsync("**/funkos");

        // 2. Catálogo ya autenticado: el botón "Añadir" solo aparece con sesión
        await _page.Locator("[data-testid='tabla-productos']").WaitForAsync();
        (await _page.Locator("[data-testid^='anadir-']").CountAsync())
            .Should().BeGreaterThan(0, "con sesión los funkos muestran el botón de añadir");
        await Task.Delay(1200);

        // 3. Añadir el primer funko al carrito (vuelve al catálogo con aviso)
        await _page.Locator("[data-testid^='anadir-']").First.ClickAsync();
        await Task.Delay(1200);

        // 4. Abrir el carrito y comprobar la línea y el total
        await _page.GotoAsync($"{Url}/carrito");
        await _page.Locator("[data-testid='tabla-carrito']").WaitForAsync();
        (await _page.Locator("[data-testid='linea-carrito']").CountAsync())
            .Should().BeGreaterThan(0, "el funko añadido tiene que aparecer en el carrito");
        (await _page.Locator("[data-testid='total-carrito']").InnerTextAsync())
            .Should().Contain("Total:");
        await Task.Delay(2000); // plano final del vídeo
    }
}
