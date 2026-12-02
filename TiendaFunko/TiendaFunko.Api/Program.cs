using Microsoft.EntityFrameworkCore;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Infrastructures;
using TiendaFunko.Shared.Seed;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddServices(builder.Configuration);
builder.Services.AddValidation();

// CORS para que RazorPages pueda consumir la API
builder.Services.AddCors(options => {
    options.AddPolicy("RazorPages", policy => {
        policy.WithOrigins(
                "http://localhost:5094",
                "https://localhost:7028")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// seed de datos iniciales (crea el esquema si no existe)
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var dbMongo = scope.ServiceProvider.GetRequiredService<AppMongoDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, dbMongo);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("RazorPages");

app.UseAuthorization();

app.MapControllers();

app.Run();