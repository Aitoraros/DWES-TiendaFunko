using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace TiendaFunko.Test.Playwright;

[TestFixture]
public class PortadaPlaywrightTests : PageTest
{
    private const string Url = "http://localhost:5094/";

    private static readonly string ScreenshotsDir =
        Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshots");

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions
        {
            RecordVideoDir = "videos/",
            RecordVideoSize = new RecordVideoSize { Width = 1280, Height = 720 },
            ViewportSize = new ViewportSize { Width = 1280, Height = 720 }
        };
    }
    
    [SetUp]
    public async Task IniciarTraza()
    {
        await Context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
    }

    [TearDown]
    public async Task GuardarTraza()
    {
        var tracePath = Path.Combine(
            TestContext.CurrentContext.WorkDirectory, 
            "traces", 
            $"{TestContext.CurrentContext.Test.Name}.zip"
        );
        Directory.CreateDirectory(Path.GetDirectoryName(tracePath)!);
    
        await Context.Tracing.StopAsync(new TracingStopOptions
        {
            Path = tracePath
        });
    }

    [Test]
    public async Task Portada_Carga_MuestraLaMarca()
    {
        await Page.GotoAsync(Url);

        await Expect(Page.Locator(".navbar-brand")).ToContainTextAsync("Tienda Funko");

        Directory.CreateDirectory(ScreenshotsDir);
        await Page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(ScreenshotsDir, "portada.png"),
            FullPage = true
        });
    }
}
