using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace TiendaFunko.Test.E2E;

/// <summary>
/// pruebas e2e de la tienda funko contra la app real corriendo en local.
/// cada test guarda una traza en bin/.../traces que se abre con el trace viewer:
///   pwsh bin/Debug/net10.0/playwright.ps1 show-trace &lt;trace.zip&gt;
/// </summary>
[TestFixture]
public class TestsPrueba : PageTest
{
    private const string Url = "http://localhost:5094";
    private string? _tracePath;

    [SetUp]
    public async Task StartTracing()
    {
        // preparo la traza para que luego pueda ver en el viewer lo que hizo el test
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
        // si hay traza guardada, la cierro y la dejo en la carpeta de traces
        if (_tracePath is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_tracePath)!);
            await Context.Tracing.StopAsync(new TracingStopOptions { Path = _tracePath });
        }
    }

    [Test]
    public async Task Catalogo_Carga_MuestraLosFunkosSembrados()
    {
        // voy al catálogo y compruebo que carga con productos
        await Page.GotoAsync($"{Url}/funkos");

        // la tabla de productos tiene que estar visible
        await Expect(Page.Locator("[data-testid='tabla-productos']")).ToBeVisibleAsync();

        // y tiene que haber al menos una tarjeta de funko
        var filas = await Page.Locator("[data-testid='fila-producto']").CountAsync();
        filas.Should().BeGreaterThan(0, "el catálogo viene sembrado con funkos");
    }

    [Test]
    public async Task Catalogo_BusquedaFiltraPorNombre()
    {
        // primero entro al catálogo y cojo el nombre de un funko cualquiera
        await Page.GotoAsync($"{Url}/funkos");
        var nombre = (await Page.Locator("[data-testid='fila-producto'] h5").First.InnerTextAsync()).Trim();
        var termino = nombre.Split(' ')[0];

        // ahora busco usando la primera palabra del nombre
        await Page.GotoAsync($"{Url}/funkos?Busqueda={Uri.EscapeDataString(termino)}");

        // la tabla sigue ahí y hay resultados para ese término
        await Expect(Page.Locator("[data-testid='tabla-productos']")).ToBeVisibleAsync();
        var filas = await Page.Locator("[data-testid='fila-producto']").CountAsync();
        filas.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task Detalles_DesdeElCatalogo_MuestraElFunko()
    {
        // entro al catálogo y me quedo con la primera tarjeta
        await Page.GotoAsync($"{Url}/funkos");
        var primeraTarjeta = Page.Locator("[data-testid='fila-producto'] a").First;
        var nombre = (await primeraTarjeta.Locator("h5").InnerTextAsync()).Trim();

        // hago clic en ella: la ficha del funko está en /funkos/{id}
        await Task.WhenAll(
            primeraTarjeta.ClickAsync(),
            Page.WaitForURLAsync("**/funkos/*"));

        // compruebo que he llegado a la ficha y que muestra el mismo funko
        await Expect(Page.Locator("h1")).ToHaveTextAsync("Ficha de Funko");
        await Expect(Page.Locator("h2.card-title")).ToHaveTextAsync(nombre);
    }

    [Test]
    public async Task Carrito_SinSesion_MuestraAvisoDeLogin()
    {
        // el carrito es público: el anónimo entra pero ve el aviso para iniciar sesión
        await Page.GotoAsync($"{Url}/carrito");

        // la url sigue siendo la del carrito (no redirige al login)
        Page.Url.Should().Contain("/carrito", "el carrito ya no está protegido por [Authorize]");

        // y se muestra el mensaje invitando a iniciar sesión
        await Expect(Page.GetByText("Inicia sesión para ver y usar tu carrito.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_MuestraElFormulario()
    {
        // voy a la página de login
        await Page.GotoAsync($"{Url}/Account/Login");

        // tiene que verse el formulario con su campo de contraseña
        await Expect(Page.Locator("form")).ToBeVisibleAsync();
        await Expect(Page.Locator("input[type='password']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task RutaInexistente_Devuelve404()
    {
        // pido una ruta que no existe a propósito
        var respuesta = await Page.GotoAsync($"{Url}/ruta-que-no-existe");

        // la app tiene que responder 404
        respuesta.Should().NotBeNull();
        respuesta!.Status.Should().Be(404);
    }
}
