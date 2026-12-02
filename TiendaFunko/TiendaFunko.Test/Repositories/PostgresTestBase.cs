using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using TiendaFunko.Shared.Entity;

namespace TiendaFunko.Test.Repositories;

public abstract class PostgresTestBase {

    private PostgreSqlContainer _postgres = null!;
    private DbContextOptions<AppDbContext> _options = null!;

    [OneTimeSetUp]
    public async Task GlobalSetUp() {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("funko_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        await _postgres.StartAsync();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var context = NewContext();
        await context.Database.EnsureCreatedAsync();
    }

    [OneTimeTearDown]
    public async Task GlobalTearDown() {
        await _postgres.DisposeAsync();
    }

    protected AppDbContext NewContext() => new(_options);
}