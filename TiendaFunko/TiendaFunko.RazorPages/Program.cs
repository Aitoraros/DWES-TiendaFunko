using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using TiendaFunko.Services;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Storage;
using TiendaFunko.Shared.Infrastructures;
using TiendaFunko.Shared.Seed;
using TiendaFunko.Shared.Services.Funkos;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddServices(builder.Configuration);
builder.Services.AddValidation();
builder.Services.AddSingleton<FunkoImageStorage>();

// Los funkos se consumen a través de la API REST (se registra después de AddServices
// para que esta implementación de IFunkoService tenga prioridad sobre FunkoService)
builder.Services.AddHttpClient<IFunkoService, FunkoApiService>(client => {
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5203");
});

var app = builder.Build();

// Almacenamiento de imágenes: la carpeta física vive en TiendaFunko.Shared/Storage
// y se expone en la ruta /storage/...
var storagePath = Path.GetFullPath(Path.Combine(
    app.Environment.ContentRootPath, "..", "TiendaFunko.Shared", "Storage"));
Directory.CreateDirectory(Path.Combine(storagePath, "funkos"));

// seed de datos iniciales (crea el esquema si no existe)
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var dbMongo = scope.ServiceProvider.GetRequiredService<AppMongoDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, dbMongo);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storagePath),
    RequestPath = "/storage"
});

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();