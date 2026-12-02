using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using Testcontainers.MongoDb;
using Testcontainers.PostgreSql;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Models;
using TiendaFunko.Shared.Seed;

namespace TiendaFunko.Test.Seed;

[TestFixture]
[TestOf(typeof(DbSeeder))]
public class DbSeederTest {

    private PostgreSqlContainer _postgres = null!;
    private MongoDbContainer _mongo = null!;
    private DbContextOptions<AppDbContext> _pgOptions = null!;
    private DbContextOptions<AppMongoDbContext> _mongoOptions = null!;

    [OneTimeSetUp]
    public async Task GlobalSetUp() {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("funko_seed_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        _mongo = new MongoDbBuilder()
            .WithImage("mongo:7.0")
            .Build();

        await Task.WhenAll(_postgres.StartAsync(), _mongo.StartAsync());

        _pgOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _mongoOptions = new DbContextOptionsBuilder<AppMongoDbContext>()
            .UseMongoDB(_mongo.GetConnectionString(), "funko_seed_test")
            .Options;

        await using var pg = new AppDbContext(_pgOptions);
        await pg.Database.EnsureCreatedAsync();
    }

    [OneTimeTearDown]
    public async Task GlobalTearDown() {
        await _postgres.DisposeAsync();
        await _mongo.DisposeAsync();
    }

    [SetUp]
    public async Task SetUp() {
        await using var pg = new AppDbContext(_pgOptions);
        await pg.Funkos.IgnoreQueryFilters().ExecuteDeleteAsync();
        await pg.Categorias.IgnoreQueryFilters().ExecuteDeleteAsync();

        await using var mongo = new AppMongoDbContext(_mongoOptions);
        var proveedores = await mongo.Proveedores.IgnoreQueryFilters().ToListAsync();
        if (proveedores.Count > 0) {
            mongo.Proveedores.RemoveRange(proveedores);
            await mongo.SaveChangesAsync();
        }
    }

    [Test]
    public async Task SeedAsync_BasesDeDatosVacias_InsertaCategoriasProveedoresYFunkosPorDefecto() {
        // arrange
        await using var pg = new AppDbContext(_pgOptions);
        await using var mongo = new AppMongoDbContext(_mongoOptions);

        // act
        await DbSeeder.SeedAsync(pg, mongo);

        // assert
        await using var pgCheck = new AppDbContext(_pgOptions);
        await using var mongoCheck = new AppMongoDbContext(_mongoOptions);

        var categorias = await pgCheck.Categorias.ToListAsync();
        var proveedores = await mongoCheck.Proveedores.ToListAsync();
        var funkos = await pgCheck.Funkos.ToListAsync();

        categorias.Should().HaveCount(6);
        categorias.Select(c => c.Id).Should().Contain(["CatDefault1", "CatDefault2", "CatDefault3", "CatDefault4", "CatDefault5", "CatDefault6"]);

        proveedores.Should().HaveCount(2);
        proveedores.Select(p => p.Id.ToString()).Should().Contain([DbSeeder.ProveedorDefaultId, DbSeeder.ProveedorSecundarioId]);

        funkos.Should().HaveCount(15);
        funkos.Select(f => f.Nombre).Should().Contain(["Luffy", "Darth Vader", "SpiderMan", "Teemo", "Goku", "Lionel Messi", "Taylor Swift", "Dwayne Johnson", "Homer Simpson", "Mario", "Batman", "Sheldon Cooper"]);
    }

    [Test]
    public async Task SeedAsync_EjecutadoDosVeces_EsIdempotenteYNoDuplicaDatos() {
        // arrange
        await using var pg = new AppDbContext(_pgOptions);
        await using var mongo = new AppMongoDbContext(_mongoOptions);
        await DbSeeder.SeedAsync(pg, mongo);

        // act
        await DbSeeder.SeedAsync(pg, mongo);

        // assert
        await using var pgCheck = new AppDbContext(_pgOptions);
        await using var mongoCheck = new AppMongoDbContext(_mongoOptions);

        (await pgCheck.Categorias.CountAsync()).Should().Be(6);
        (await mongoCheck.Proveedores.CountAsync()).Should().Be(2);
        (await pgCheck.Funkos.CountAsync()).Should().Be(15);
    }

    [Test]
    public async Task SeedAsync_ConDatosPrevios_NoSobrescribeNiAnadeRegistros() {
        // arrange
        await using var pg = new AppDbContext(_pgOptions);
        await using var mongo = new AppMongoDbContext(_mongoOptions);

        var categoriaPropia = new Categoria {
            Id = "CatCustom01",
            Nombre = "Personalizada",
            CreatedAt = DateTime.UtcNow
        };
        pg.Categorias.Add(categoriaPropia);
        await pg.SaveChangesAsync();

        var proveedorPropio = new Proveedor {
            Id = ObjectId.GenerateNewId(),
            Nombre = "Proveedor Propio",
            Email = "propio@test.com",
            Telefono = "+34600000000",
            CreatedAt = DateTime.UtcNow
        };
        mongo.Proveedores.Add(proveedorPropio);
        await mongo.SaveChangesAsync();

        pg.Funkos.Add(new Funko {
            Nombre = "Funko Propio",
            Precio = 25.00m,
            Stock = 4,
            Imagen = "/images/default-image.jpg",
            CategoriaId = categoriaPropia.Id,
            ProveedorId = proveedorPropio.Id.ToString(),
            CreatedAt = DateTime.UtcNow
        });
        await pg.SaveChangesAsync();

        // act
        await DbSeeder.SeedAsync(pg, mongo);

        // assert
        await using var pgCheck = new AppDbContext(_pgOptions);
        await using var mongoCheck = new AppMongoDbContext(_mongoOptions);

        (await pgCheck.Categorias.CountAsync()).Should().Be(1);
        (await mongoCheck.Proveedores.CountAsync()).Should().Be(1);
        (await pgCheck.Funkos.CountAsync()).Should().Be(1);
    }
}