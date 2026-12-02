using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Models;
using TiendaFunko.Shared.Repositories.Categorias;

namespace TiendaFunko.Test.Repositories;

[TestFixture]
[TestOf(typeof(CategoriaRepository))]
public class CategoriaRepositoryTest {

    private const string IdInexistente = "inexistente";

    private static Categoria NuevaCategoria(string nombre = "Marvel", bool isDeleted = false) => new() {
        Nombre = nombre,
        CreatedAt = DateTime.UtcNow,
        IsDeleted = isDeleted,
        DeletedAt = isDeleted ? DateTime.UtcNow : null
    };

    [TestFixture]
    public class CasosValidos : PostgresTestBase {

        private AppDbContext _context = null!;
        private ICategoriaRepository _repository = null!;

        [SetUp]
        public async Task SetUp() {
            _context = NewContext();

            // BD limpia en cada test: primero funkos (FK Restrict) y después categorías
            await _context.Funkos.IgnoreQueryFilters().ExecuteDeleteAsync();
            await _context.Categorias.IgnoreQueryFilters().ExecuteDeleteAsync();

            _repository = new CategoriaRepository(_context);
        }

        [TearDown]
        public async Task TearDown() => await _context.DisposeAsync();

        [Test]
        public async Task GetAllAsync_ConDatos_DevuelveNoBorradasOrdenadasPorNombre() {
            // arrange
            await _context.Categorias.AddRangeAsync(
                NuevaCategoria("Star Wars"),
                NuevaCategoria("Anime"),
                NuevaCategoria("Borrada", isDeleted: true)
            );
            await _context.SaveChangesAsync();

            // act
            var resultado = await _repository.GetAllAsync();

            // assert
            resultado.Select(c => c.Nombre).Should().Equal("Anime", "Star Wars");
        }

        [Test]
        public async Task GetByIdAsync_CategoriaExiste_DevuelveCategoria() {
            // arrange
            var creada = NuevaCategoria("DC Comics");
            await _context.Categorias.AddAsync(creada);
            await _context.SaveChangesAsync();

            // act
            var resultado = await _repository.GetByIdAsync(creada.Id);

            // assert
            resultado.Should().NotBeNull();
            resultado!.Id.Should().Be(creada.Id);
            resultado.Nombre.Should().Be("DC Comics");
        }
    }

    [TestFixture]
    public class CasosInvalidos : PostgresTestBase {

        private AppDbContext _context = null!;
        private ICategoriaRepository _repository = null!;

        [SetUp]
        public async Task SetUp() {
            _context = NewContext();

            await _context.Funkos.IgnoreQueryFilters().ExecuteDeleteAsync();
            await _context.Categorias.IgnoreQueryFilters().ExecuteDeleteAsync();

            _repository = new CategoriaRepository(_context);
        }

        [TearDown]
        public async Task TearDown() => await _context.DisposeAsync();

        [Test]
        public async Task GetAllAsync_SinCategoriasActivas_DevuelveListaVacia() {
            // arrange
            await _context.Categorias.AddAsync(NuevaCategoria("Oculta", isDeleted: true));
            await _context.SaveChangesAsync();

            // act
            var resultado = await _repository.GetAllAsync();

            // assert
            resultado.Should().BeEmpty();
        }

        [TestCase(false, TestName = "GetByIdAsync_CategoriaNoExiste_DevuelveNull")]
        [TestCase(true, TestName = "GetByIdAsync_CategoriaBorrada_DevuelveNull")]
        public async Task GetByIdAsync_CategoriaNoDisponible_DevuelveNull(bool borrada) {
            // arrange
            var id = IdInexistente;
            if (borrada) {
                var creada = NuevaCategoria("Eliminada", isDeleted: true);
                await _context.Categorias.AddAsync(creada);
                await _context.SaveChangesAsync();
                id = creada.Id;
            }

            // act
            var resultado = await _repository.GetByIdAsync(id);

            // assert
            resultado.Should().BeNull();
        }
    }
}