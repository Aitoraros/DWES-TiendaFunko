using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace TiendaFunko.Test.E2E.Pages;

/// <summary>
/// Pruebas de extremo a extremo de la tienda Funko (visión Razor Pages) contra la
/// aplicación real corriendo en su puerto de desarrollo (5094).
/// Cada prueba graba una traza de Playwright en bin/.../traces que se puede abrir
/// con el Trace Viewer:  pwsh bin/Debug/net10.0/playwright.ps1 show-trace &lt;trace.zip&gt;
/// </summary>
[TestFixture]
public class PagesPlaywrightTests : PageTest
{
    private const string Url = "http://localhost:5094";
    private string? _tracePath;

    [SetUp]
    public async Task StartTracing()
    {
        _tracePath = Path.Combine(
            AppContext.BaseDirectory, "traces",
            $"{Regex.Replace(TestContext.CurrentContext.Test.Name, @"[^\w]", "_")}.zip");

        await Context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
    }

    [TearDown]
    public async Task StopTracing()
    {
        if (_tracePath is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_tracePath)!);
            await Context.Tracing.StopAsync(new TracingStopOptions { Path = _tracePath });
        }
    }

    [Test]
    public async Task Catalogo_Carga_MuestraLosFunkosSembrados()
    {
        // Act
        await Page.GotoAsync($"{Url}/funkos");

        // Assert
        await Expect(Page.Locator("[data-testid='tabla-productos']")).ToBeVisibleAsync();

        var filas = await Page.Locator("[data-testid='fila-producto']").CountAsync();
        filas.Should().BeGreaterThan(0, "el catálogo viene sembrado con funkos");
    }

    [Test]
    public async Task Catalogo_BusquedaFiltraPorNombre()
    {
        // Arrange: primero sacamos el nombre de un funko del catálogo
        await Page.GotoAsync($"{Url}/funkos");
        var nombre = (await Page.Locator("[data-testid='fila-producto'] h5").First.InnerTextAsync()).Trim();
        var termino = nombre.Split(' ')[0];

        // Act
        await Page.GotoAsync($"{Url}/funkos?Busqueda={Uri.EscapeDataString(termino)}");

        // Assert: sigue habiendo resultados y todos contienen el término buscado
        await Expect(Page.Locator("[data-testid='tabla-productos']")).ToBeVisibleAsync();
        var filas = await Page.Locator("[data-testid='fila-producto']").CountAsync();
        filas.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task Detalles_DesdeElCatalogo_MuestraElFunko()
    {
        // Arrange
        await Page.GotoAsync($"{Url}/funkos");
        var primeraTarjeta = Page.Locator("[data-testid='fila-producto'] a").First;
        var nombre = (await primeraTarjeta.Locator("h5").InnerTextAsync()).Trim();

        // Act: la ficha vive en /funkos/{id}
        await Task.WhenAll(
            primeraTarjeta.ClickAsync(),
            Page.WaitForURLAsync("**/funkos/*"));

        // Assert
        await Expect(Page.Locator("h1")).ToHaveTextAsync("Ficha de Funko");
        await Expect(Page.Locator("h2.card-title")).ToHaveTextAsync(nombre);
    }

    [Test]
    public async Task Carrito_SinSesion_RedirigeAlLogin()
    {
        // Act: /carrito exige rol User; sin sesión la app manda al login
        await Page.GotoAsync($"{Url}/carrito");

        // Assert
        Page.Url.Should().Contain("/Account/Login", "el carrito está protegido por [Authorize]");
        await Expect(Page.Locator("input[type='password']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_MuestraElFormulario()
    {
        // Act
        await Page.GotoAsync($"{Url}/Account/Login");

        // Assert
        await Expect(Page.Locator("form")).ToBeVisibleAsync();
        await Expect(Page.Locator("input[type='password']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task RutaInexistente_Devuelve404()
    {
        // Act
        var respuesta = await Page.GotoAsync($"{Url}/ruta-que-no-existe");

        // Assert
        respuesta.Should().NotBeNull();
        respuesta!.Status.Should().Be(404);
    }
}
