using CloudinaryDotNet;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TiendaFunko.Infrastructures;
using TiendaFunko.Identity;
using TiendaFunko.Services;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Infrastructures;
using TiendaFunko.Shared.Models;
using TiendaFunko.Shared.Seed;
using TiendaFunko.Shared.Services.Cart;
using TiendaFunko.Shared.Services.Funkos;
using TiendaFunko.Shared.Storage;

var builder = WebApplication.CreateBuilder(args);

// Render inyecta la variable PORT; en local se usa el puerto de launchSettings
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port)) {
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Add services to the container.
builder.Services.AddRazorPages(options => {
    options.Conventions.AuthorizeFolder("/Funkos");
    options.Conventions.AllowAnonymousToPage("/Funkos/Index");
    options.Conventions.AllowAnonymousToPage("/Funkos/Detalles");
})
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddIdentity<AppUser, IdentityRole<long>>(options => {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<SpanishIdentityErrorDescriber>();

// Validar el security stamp en cada petición: si el stamp cambia
// (por ejemplo al rotarlo en el arranque) la cookie queda invalidada al momento.
builder.Services.Configure<SecurityStampValidatorOptions>(options => {
    options.ValidationInterval = TimeSpan.Zero;
});

builder.Services.ConfigureApplicationCookie(options => {
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});
builder.Services.AddServices(builder.Configuration);
builder.Services.AddValidation();

var cloudinaryUrl = builder.Configuration["Cloudinary:Url"];
if (!string.IsNullOrEmpty(cloudinaryUrl))
{
    var cloudinary = new Cloudinary(cloudinaryUrl) { Api = { Secure = true } };
    builder.Services.AddSingleton(cloudinary);
    builder.Services.AddSingleton<IFunkoImageStorage, CloudinaryImageStorage>();
}
else
{
    // Sin configuración (desarrollo local): disco como hasta ahora
    builder.Services.AddSingleton<IFunkoImageStorage, FunkoImageStorage>();
}

// Carrito de la compra en sesión (solo RazorPages)
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddScoped<ICartService, CartService>();

// Los funkos se consumen a través de la API REST (se registra después de AddServices
// para que esta implementación de IFunkoService tenga prioridad sobre FunkoService)
builder.Services.AddHttpClient<IFunkoService, FunkoApiService>(client => {
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5203");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope()) {
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var db = services.GetRequiredService<AppDbContext>();

    await db.Database.EnsureCreatedAsync();
    await UserRoleSeeder.SeedIdentityAsync(services, logger);

    // Al arrancar se rota el security stamp de todos los usuarios: cualquier cookie
    // de autenticación emitida antes del reinicio queda invalidada y nadie entra
    // logueado "por defecto".
    var userManager = services.GetRequiredService<UserManager<AppUser>>();
    var usuarios = await userManager.Users.ToListAsync();
    foreach (var usuario in usuarios)
    {
        await userManager.UpdateSecurityStampAsync(usuario);
    }
}

// Las imágenes se guardan en wwwroot/images/funkos y las sirve el static files por defecto.
Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath, "images", "funkos"));

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAppLocalization();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();