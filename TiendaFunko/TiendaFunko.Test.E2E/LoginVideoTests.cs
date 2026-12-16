using FluentAssertions;
using Microsoft.Playwright;

namespace TiendaFunko.Test.E2E;

/// <summary>
/// test que graba un vídeo del flujo de registro y compra:
/// crea una cuenta nueva, entra al catálogo, añade un funko al carrito
/// y enseña el carrito. el vídeo queda en bin/.../videos/LoginFlujo.webm
/// para poder ponerlo en la presentación.
/// </summary>
[TestFixture]
public class LoginVideoTests
{
    // para no estas escribiendo lo mismo todo el rato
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

        // 1. Iniciar grabación de traza interactiva
        await _context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });

        _page = await _context.NewPageAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        // 2. Guardar la traza antes de cerrar el contexto
        var tracePath = Path.Combine(AppContext.BaseDirectory, "traces", "LoginFlujo.zip");
        Directory.CreateDirectory(Path.GetDirectoryName(tracePath)!);
        await _context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });

        var video = _page.Video;
        await _context.CloseAsync();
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
        // genero un email nuevo cada vez para que el registro no choque con usuarios anteriores
        var email = $"megustanlospepinosgordosdeleganes.{Guid.NewGuid():N}@test.dev";
        const string password = "Megustanlospepinosgordosdeleganes123@";

        // voy a registro y relleno el formulario; al registrarse entra solo a la tienda
        await _page.GotoAsync($"{Url}/Account/Registro");
        await _page.Locator("input[name='Input.Nombre']").FillAsync("Funko");
        await _page.Locator("input[name='Input.Apellidos']").FillAsync("E2E");
        await _page.Locator("input[name='Input.Email']").FillAsync(email);
        await _page.Locator("input[name='Input.Password']").FillAsync(password);
        await _page.Locator("input[name='Input.ConfirmPassword']").FillAsync(password);
        await _page.GetByRole(AriaRole.Button, new() { Name = "Registrarse" }).ClickAsync();
        await _page.WaitForURLAsync("**/funkos");

        // ya estoy dentro: el catálogo muestra el botón de añadir solo si hay sesión
        await _page.Locator("[data-testid='tabla-productos']").WaitForAsync();
        (await _page.Locator("[data-testid^='anadir-']").CountAsync())
            .Should().BeGreaterThan(0, "con sesión los funkos muestran el botón de añadir");
        // hago una pausa para que en el vídeo se aprecie el catálogo
        await Task.Delay(1200);

        // añado el primer funko al carrito (la app me devuelve al catálogo con un aviso)
        await _page.Locator("[data-testid^='anadir-']").First.ClickAsync();
        await Task.Delay(1200);

        // abro el carrito y compruebo que la línea y el total están ahí
        await _page.GotoAsync($"{Url}/carrito");
        await _page.Locator("[data-testid='tabla-carrito']").WaitForAsync();
        (await _page.Locator("[data-testid='linea-carrito']").CountAsync())
            .Should().BeGreaterThan(0, "el funko añadido tiene que aparecer en el carrito");
        (await _page.Locator("[data-testid='total-carrito']").InnerTextAsync())
            .Should().Contain("Total:");
        // dejo el carrito un momento en pantalla para que se vea bien en el vídeo
        await Task.Delay(2000);
    }
}
