using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using TiendaFunko.Shared.Entity;
using TiendaFunko.Shared.Models;
using TiendaFunko.Shared.Repositories.Proveedores;

namespace TiendaFunko.Test.Repositories;

[TestFixture]
[TestOf(typeof(ProveedorRepository))]
public class ProveedorRepositoryTest {

    private static Proveedor NuevoProveedor(string nombre = "Funko Europe", bool isDeleted = false) => new() {
        Id = ObjectId.GenerateNewId(),
        Nombre = nombre,
        IsDeleted = isDeleted
    };

    [TestFixture]
    public class CasosValidos : MongoTestBase {

        private AppMongoDbContext _context = null!;
        private IProveedorRepository _repository = null!;

        [SetUp]
        public async Task SetUp() {
            _context = NewContext();

            // BD limpia en cada test
            var existentes = await _context.Proveedores.IgnoreQueryFilters().ToListAsync();
            if (existentes.Count > 0) {
                _context.Proveedores.RemoveRange(existentes);
                await _context.SaveChangesAsync();
            }

            _repository = new ProveedorRepository(_context);
        }

        [TearDown]
        public async Task TearDown() => await _context.DisposeAsync();

        [Test]
        public async Task GetAllAsync_ConDatos_DevuelveNoBorradosOrdenadosPorNombre() {
            // arrange
            await _context.Proveedores.AddRangeAsync(
                NuevoProveedor("Zeta Distribuciones"),
                NuevoProveedor("Alfa Toy"),
                NuevoProveedor("Borrado S.L.", isDeleted: true)
            );
            await _context.SaveChangesAsync();

            // act
            var resultado = await _repository.GetAllAsync();

            // assert
            resultado.Select(p => p.Nombre).Should().Equal("Alfa Toy", "Zeta Distribuciones");
        }

        [Test]
        public async Task GetByIdAsync_ProveedorExiste_DevuelveProveedor() {
            // arrange
            var creado = NuevoProveedor("Bandai");
            await _context.Proveedores.AddAsync(creado);
            await _context.SaveChangesAsync();

            // act
            var resultado = await _repository.GetByIdAsync(creado.Id.ToString());

            // assert
            resultado.Should().NotBeNull();
            resultado!.Id.Should().Be(creado.Id);
            resultado.Nombre.Should().Be("Bandai");
        }
    }

    [TestFixture]
    public class CasosInvalidos : MongoTestBase {

        private AppDbContext _unused = null!;
        private AppMongoDbContext _context = null!;
        private IProveedorRepository _repository = null!;

        [SetUp]
        public async Task SetUp() {
            _context = NewContext();

            var existentes = await _context.Proveedores.IgnoreQueryFilters().ToListAsync();
            if (existentes.Count > 0) {
                _context.Proveedores.RemoveRange(existentes);
                await _context.SaveChangesAsync();
            }

            _repository = new ProveedorRepository(_context);
        }

        [TearDown]
        public async Task TearDown() => await _context.DisposeAsync();

        [Test]
        public async Task GetAllAsync_SinProveedoresActivos_DevuelveListaVacia() {
            // arrange
            await _context.Proveedores.AddAsync(NuevoProveedor("Inactivo", isDeleted: true));
            await _context.SaveChangesAsync();

            // act
            var resultado = await _repository.GetAllAsync();

            // assert
            resultado.Should().BeEmpty();
        }

        [TestCase(false, TestName = "GetByIdAsync_ProveedorNoExiste_DevuelveNull")]
        [TestCase(true, TestName = "GetByIdAsync_ProveedorBorrado_DevuelveNull")]
        public async Task GetByIdAsync_ProveedorNoDisponible_DevuelveNull(bool borrado) {
            // arrange
            var id = ObjectId.GenerateNewId().ToString();
            if (borrado) {
                var creado = NuevoProveedor("Eliminado", isDeleted: true);
                await _context.Proveedores.AddAsync(creado);
                await _context.SaveChangesAsync();
                id = creado.Id.ToString();
            }

            // act
            var resultado = await _repository.GetByIdAsync(id);

            // assert
            resultado.Should().BeNull();
        }

        [TestCase("", TestName = "GetByIdAsync_IdVacio_DevuelveNull")]
        [TestCase("no-es-un-object-id", TestName = "GetByIdAsync_FormatoInvalido_DevuelveNull")]
        [TestCase("12345", TestName = "GetByIdAsync_LongitudIncorrecta_DevuelveNull")]
        public async Task GetByIdAsync_ObjectIdInvalido_DevuelveNull(string idInvalido) {
            // act
            var resultado = await _repository.GetByIdAsync(idInvalido);

            // assert
            resultado.Should().BeNull();
        }
    }
}