using Microsoft.EntityFrameworkCore;
using Testcontainers.MongoDb;
using TiendaFunko.Shared.Entity;

namespace TiendaFunko.Test.Repositories;

public abstract class MongoTestBase {

    private MongoDbContainer _mongo = null!;
    private DbContextOptions<AppMongoDbContext> _options = null!;

    [OneTimeSetUp]
    public async Task GlobalSetUp() {
        _mongo = new MongoDbBuilder()
            .WithImage("mongo:7.0")
            .Build();

        await _mongo.StartAsync();

        _options = new DbContextOptionsBuilder<AppMongoDbContext>()
            .UseMongoDB(_mongo.GetConnectionString(), "funko_test")
            .Options;
    }

    [OneTimeTearDown]
    public async Task GlobalTearDown() {
        await _mongo.DisposeAsync();
    }

    protected AppMongoDbContext NewContext() => new(_options);
}