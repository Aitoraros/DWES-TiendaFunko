using Microsoft.EntityFrameworkCore;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Infrastructures;
using TiendaFunko.Shared.Seed;

var builder = WebApplication.CreateBuilder(args);

// Render inyecta la variable PORT; en local se usa el puerto de launchSettings
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port)) {
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddServices(builder.Configuration);
builder.Services.AddValidation();

// CORS para que RazorPages pueda consumir la API.
// En producción se configura con la variable de entorno Cors__AllowedOrigins
// (orígenes separados por ';'). En local se permiten los orígenes de desarrollo.
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
builder.Services.AddCors(options => {
    options.AddPolicy("RazorPages", policy => {
        policy.WithOrigins(corsOrigins ?? new[] {
                "http://localhost:5094",
                "https://localhost:7028"})
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// seed de datos iniciales (crea el esquema si no existe)
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var dbMongo = scope.ServiceProvider.GetRequiredService<AppMongoDbContext>();
    if (Environment.GetEnvironmentVariable("RESET_DB") == "true") {
        await db.Database.EnsureDeletedAsync();
    }
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, dbMongo);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

app.UseCors("RazorPages");

app.UseAuthorization();

app.MapControllers();

app.Run();