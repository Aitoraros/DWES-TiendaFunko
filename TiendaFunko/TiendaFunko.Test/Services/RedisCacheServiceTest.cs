using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TiendaFunko.Shared.Configuration;
using TiendaFunko.Shared.Services.Cache;

namespace TiendaFunko.Test.Services;

[TestFixture]
[TestOf(typeof(RedisCacheService))]
public class RedisCacheServiceTest {

    private record DatoPrueba(int Id, string Nombre);

    [TestFixture]
    public class CasosValidos {

        private IDistributedCache _distributedCache = null!;
        private RedisCacheService _service = null!;

        [SetUp]
        public void SetUp() {
            _distributedCache = new MemoryDistributedCache(
                Options.Create(new MemoryDistributedCacheOptions()));

            var cacheOptions = Options.Create(new CacheOptions {
                DefaultExpirationMinutes = 5,
                SlidingExpirationMinutes = 2
            });

            _service = new RedisCacheService(_distributedCache, cacheOptions);
        }

        [Test]
        public async Task SetAsyncYGetAsync_ObjetoComplejo_SerializaYDeserializaCorrectamente() {
            // arrange
            var dato = new DatoPrueba(1, "Spider-Man");

            // act
            await _service.SetAsync("funko:1", dato);
            var resultado = await _service.GetAsync<DatoPrueba>("funko:1");

            // assert
            resultado.Should().NotBeNull();
            resultado.Should().Be(dato);
            (await _service.ExistsAsync("funko:1")).Should().BeTrue();
        }

        [Test]
        public async Task RemoveAsync_ClaveExistente_EliminaEntrada() {
            // arrange
            await _service.SetAsync("funko:2", new DatoPrueba(2, "Iron Man"));

            // act
            await _service.RemoveAsync("funko:2");

            // assert
            (await _service.ExistsAsync("funko:2")).Should().BeFalse();
            (await _service.GetAsync<DatoPrueba>("funko:2")).Should().BeNull();
        }

        [Test]
        public async Task GetOrSetAsync_ClaveNoExiste_EjecutaFactoryUnaSolaVezYCachea() {
            // arrange
            var llamadas = 0;
            Task<DatoPrueba> Factory() {
                llamadas++;
                return Task.FromResult(new DatoPrueba(3, "Venom"));
            }

            // act
            var primero = await _service.GetOrSetAsync("funko:factory", Factory);
            var segundo = await _service.GetOrSetAsync("funko:factory", Factory);

            // assert
            primero.Should().Be(new DatoPrueba(3, "Venom"));
            segundo.Should().Be(new DatoPrueba(3, "Venom"));
            llamadas.Should().Be(1);
        }
    }

    [TestFixture]
    public class CasosInvalidos {

        private IDistributedCache _distributedCache = null!;
        private RedisCacheService _service = null!;

        [SetUp]
        public void SetUp() {
            _distributedCache = new MemoryDistributedCache(
                Options.Create(new MemoryDistributedCacheOptions()));

            var cacheOptions = Options.Create(new CacheOptions {
                DefaultExpirationMinutes = 5,
                SlidingExpirationMinutes = 2
            });

            _service = new RedisCacheService(_distributedCache, cacheOptions);
        }

        [Test]
        public async Task GetAsync_ClaveNoExiste_DevuelveDefault() {
            // act
            var resultado = await _service.GetAsync<DatoPrueba>("clave:inexistente");

            // assert
            resultado.Should().BeNull();
        }

        [Test]
        public async Task ExistsAsync_ClaveNoExiste_DevuelveFalse() {
            // act
            var existe = await _service.ExistsAsync("clave:inexistente");

            // assert
            existe.Should().BeFalse();
        }

        [Test]
        public async Task GetOrSetAsync_FactoryDevuelveNull_NoGuardaEnCache() {
            // arrange
            static Task<DatoPrueba?> FactoryNula() => Task.FromResult<DatoPrueba?>(null);

            // act
            var resultado = await _service.GetOrSetAsync("clave:nula", FactoryNula);

            // assert
            resultado.Should().BeNull();
            (await _service.ExistsAsync("clave:nula")).Should().BeFalse();
        }
    }
}