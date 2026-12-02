using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TiendaFunko.Shared.Configuration;
using TiendaFunko.Shared.Services.Cache;

namespace TiendaFunko.Test.Services;

[TestFixture]
[TestOf(typeof(MemoryCacheService))]
public class MemoryCacheServiceTest {

    private IMemoryCache _memoryCache = null!;
    private MemoryCacheService _service = null!;

    [SetUp]
    public void SetUp() {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        var options = Options.Create(new CacheOptions {
            DefaultExpirationMinutes = 5,
            SlidingExpirationMinutes = 2
        });
        _service = new MemoryCacheService(_memoryCache, options);
    }

    [TearDown]
    public void TearDown() => _memoryCache.Dispose();

    [Test]
    public async Task SetAsyncYGetAsync_ClaveValida_GuardaYRecuperaValor() {
        // act
        await _service.SetAsync("clave:1", "valor-prueba");
        var resultado = await _service.GetAsync<string>("clave:1");

        // assert
        resultado.Should().Be("valor-prueba");
        (await _service.ExistsAsync("clave:1")).Should().BeTrue();
    }

    [Test]
    public async Task RemoveAsync_ClaveExistente_EliminaEntrada() {
        // arrange
        await _service.SetAsync("clave:1", "valor-prueba");

        // act
        await _service.RemoveAsync("clave:1");

        // assert
        (await _service.ExistsAsync("clave:1")).Should().BeFalse();
        (await _service.GetAsync<string>("clave:1")).Should().BeNull();
    }

    [Test]
    public async Task GetOrSetAsync_ClaveYaExiste_DevuelveCacheSinEjecutarFactory() {
        // arrange
        await _service.SetAsync("clave:existente", "valor-cacheado");
        var factoryLlamada = false;
        Task<string> Factory() {
            factoryLlamada = true;
            return Task.FromResult("generado");
        }

        // act
        var resultado = await _service.GetOrSetAsync("clave:existente", Factory);

        // assert
        resultado.Should().Be("valor-cacheado");
        factoryLlamada.Should().BeFalse();
    }

    [Test]
    public async Task GetOrSetAsync_ClaveNoExiste_EjecutaFactoryUnaSolaVezYCachea() {
        // arrange
        var llamadas = 0;
        Task<string> Factory() {
            llamadas++;
            return Task.FromResult("generado");
        }

        // act
        var primero = await _service.GetOrSetAsync("clave:factory", Factory);
        var segundo = await _service.GetOrSetAsync("clave:factory", Factory);

        // assert
        primero.Should().Be("generado");
        segundo.Should().Be("generado");
        llamadas.Should().Be(1);
    }
}