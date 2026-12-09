using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using Moq;
using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Models;
using TiendaFunko.Shared.Repositories;
using TiendaFunko.Shared.Repositories.Categorias;
using TiendaFunko.Shared.Repositories.Proveedores;
using TiendaFunko.Shared.Services.Cache;
using TiendaFunko.Shared.Services.Funkos;

namespace TiendaFunko.Test.Services;

[TestFixture]
[TestOf(typeof(FunkoService))]
public class FunkoServiceTest {

    private const string CategoriaId = "CatDefault1";
    private const string ProveedorId = "672f1a8b3c9d4e5f6a7b8c9d";

    private static Categoria CrearCategoria() => new() {
        Id = CategoriaId,
        Nombre = "Anime",
        CreatedAt = DateTime.UtcNow
    };

    private static Proveedor CrearProveedor(bool isDeleted = false) => new() {
        Id = ObjectId.Parse(ProveedorId),
        Nombre = "Distribuidores Funko España",
        Email = "contacto@funkodist.es",
        Telefono = "+34912345678",
        IsDeleted = isDeleted
    };

    private static Funko CrearFunko(long id = 1, string nombre = "Luffy") => new() {
        Id = id,
        Nombre = nombre,
        Precio = 19.99m,
        Stock = 10,
        Imagen = "/images/default-image.jpg",
        CategoriaId = CategoriaId,
        Categoria = CrearCategoria(),
        ProveedorId = ProveedorId,
        CreatedAt = DateTime.UtcNow
    };

    [TestFixture]
    public class CasosValidos {

        private Mock<IFunkosRepository> _funkoRepo = null!;
        private Mock<ICategoriaRepository> _categoriaRepo = null!;
        private Mock<IProveedorRepository> _proveedorRepo = null!;
        private Mock<IValidator<CreateFunkoDto>> _createValidator = null!;
        private Mock<IValidator<UpdateFunkoDto>> _updateValidator = null!;
        private Mock<ICacheService> _cache = null!;
        private FunkoService _service = null!;

        [SetUp]
        public void SetUp() {
            _funkoRepo = new Mock<IFunkosRepository>();
            _categoriaRepo = new Mock<ICategoriaRepository>();
            _proveedorRepo = new Mock<IProveedorRepository>();
            _createValidator = new Mock<IValidator<CreateFunkoDto>>();
            _updateValidator = new Mock<IValidator<UpdateFunkoDto>>();
            _cache = new Mock<ICacheService>();

            _service = new FunkoService(
                _funkoRepo.Object,
                _categoriaRepo.Object,
                _proveedorRepo.Object,
                _createValidator.Object,
                _updateValidator.Object,
                _cache.Object,
                NullLogger<FunkoService>.Instance
            );
        }

        [Test]
        public async Task GetAllAsync_FunkosConProveedorValido_MapeaTodosYOmiteHuerfanos() {
            // arrange
            var funkoValido = CrearFunko(1, "Luffy");
            var funkoSinProveedor = CrearFunko(2, "Zoro");
            funkoSinProveedor.ProveedorId = "672f1a8b3c9d4e5f6a7b8c9f";

            _funkoRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([funkoValido, funkoSinProveedor]);
            _proveedorRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([CrearProveedor()]);

            // act
            var resultado = await _service.GetAllAsync();

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Should().HaveCount(1);
            resultado.Value[0].Nombre.Should().Be("Luffy");
        }

        [Test]
        public async Task GetByIdAsync_EnCache_DevuelveCacheSinConsultarRepositorios() {
            // arrange
            var dtoCacheado = new ResponseFunkoDto(
                1, "Luffy", 19.99m, 10, 0, "/images/default-image.jpg",
                null!, null!, DateTime.UtcNow, null);
            _cache.Setup(c => c.GetAsync<ResponseFunkoDto>("funko:1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(dtoCacheado);

            // act
            var resultado = await _service.GetByIdAsync(1);

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Should().BeSameAs(dtoCacheado);
            _funkoRepo.Verify(r => r.GetByIdAsync(It.IsAny<long>()), Times.Never);
        }

        [Test]
        public async Task GetByIdAsync_NoEnCache_ConsultaRepositoriosYGuardaEnCache() {
            // arrange
            _cache.Setup(c => c.GetAsync<ResponseFunkoDto>("funko:1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ResponseFunkoDto?)null);
            _funkoRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CrearFunko(1));
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync(CrearProveedor());

            // act
            var resultado = await _service.GetByIdAsync(1);

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Nombre.Should().Be("Luffy");
            _cache.Verify(c => c.SetAsync("funko:1", It.IsAny<ResponseFunkoDto>(), null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task RegisterVisitAsync_FunkoExiste_IncrementaYDevuelveDtoActualizado() {
            // arrange
            var funko = CrearFunko(1);
            funko.Visitas = 4;
            _funkoRepo.Setup(r => r.IncrementVisitsAsync(1)).ReturnsAsync(funko);
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync(CrearProveedor());
            _cache.Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // act
            var resultado = await _service.RegisterVisitAsync(1);

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Visitas.Should().Be(4);
            _cache.Verify(c => c.RemoveAsync("funko:1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task GetByNameAsync_FunkoExiste_HaceTrimYDevuelveDto() {
            // arrange
            _funkoRepo.Setup(r => r.GetByNameAsync("Luffy")).ReturnsAsync(CrearFunko(1, "Luffy"));
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync(CrearProveedor());

            // act
            var resultado = await _service.GetByNameAsync("  Luffy  ");

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Nombre.Should().Be("Luffy");
        }

        [Test]
        public async Task AddAsync_DtoValido_CreaYDevuelveResponseDto() {
            // arrange
            var dto = new CreateFunkoDto("Goku", 24.99m, 5, CategoriaId, ProveedorId, null);
            var creado = CrearFunko(10, "Goku");

            _createValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _categoriaRepo.Setup(r => r.GetByIdAsync(CategoriaId)).ReturnsAsync(CrearCategoria());
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync(CrearProveedor());
            _funkoRepo.Setup(r => r.AddAsync(It.IsAny<Funko>())).ReturnsAsync(creado);
            _funkoRepo.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(creado);

            // act
            var resultado = await _service.AddAsync(dto);

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Id.Should().Be(10);
            resultado.Value.Nombre.Should().Be("Goku");
        }

        [Test]
        public async Task UpdateAsync_DatosValidos_ActualizaEInvalidaCache() {
            // arrange
            var dto = new UpdateFunkoDto("Luffy Gear 5", 29.99m, 3, CategoriaId, ProveedorId, "gear5.png");
            var existente = CrearFunko(1, "Luffy");
            var actualizado = CrearFunko(1, "Luffy Gear 5");

            _updateValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _funkoRepo.SetupSequence(r => r.GetByIdAsync(1))
                .ReturnsAsync(existente)
                .ReturnsAsync(actualizado);
            _categoriaRepo.Setup(r => r.GetByIdAsync(CategoriaId)).ReturnsAsync(CrearCategoria());
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync(CrearProveedor());
            _funkoRepo.Setup(r => r.UpdateAsync(existente)).ReturnsAsync(actualizado);

            // act
            var resultado = await _service.UpdateAsync(1, dto);

            // assert
            resultado.IsSuccess.Should().BeTrue();
            resultado.Value.Nombre.Should().Be("Luffy Gear 5");
            _cache.Verify(c => c.RemoveAsync("funko:1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task DeleteAsync_FunkoExiste_BorraEInvalidaCache() {
            // arrange
            _funkoRepo.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

            // act
            var resultado = await _service.DeleteAsync(1);

            // assert
            resultado.IsSuccess.Should().BeTrue();
            _cache.Verify(c => c.RemoveAsync("funko:1", It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [TestFixture]
    public class CasosInvalidos {

        private Mock<IFunkosRepository> _funkoRepo = null!;
        private Mock<ICategoriaRepository> _categoriaRepo = null!;
        private Mock<IProveedorRepository> _proveedorRepo = null!;
        private Mock<IValidator<CreateFunkoDto>> _createValidator = null!;
        private Mock<IValidator<UpdateFunkoDto>> _updateValidator = null!;
        private Mock<ICacheService> _cache = null!;
        private FunkoService _service = null!;

        [SetUp]
        public void SetUp() {
            _funkoRepo = new Mock<IFunkosRepository>();
            _categoriaRepo = new Mock<ICategoriaRepository>();
            _proveedorRepo = new Mock<IProveedorRepository>();
            _createValidator = new Mock<IValidator<CreateFunkoDto>>();
            _updateValidator = new Mock<IValidator<UpdateFunkoDto>>();
            _cache = new Mock<ICacheService>();

            _service = new FunkoService(
                _funkoRepo.Object,
                _categoriaRepo.Object,
                _proveedorRepo.Object,
                _createValidator.Object,
                _updateValidator.Object,
                _cache.Object,
                NullLogger<FunkoService>.Instance
            );
        }

        [Test]
        public async Task GetByIdAsync_FunkoNoExiste_DevuelveFailureNotFound() {
            // arrange
            _cache.Setup(c => c.GetAsync<ResponseFunkoDto>("funko:99", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ResponseFunkoDto?)null);
            _funkoRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Funko?)null);

            // act
            var resultado = await _service.GetByIdAsync(99);

            // assert
            resultado.IsFailure.Should().BeTrue();
        }

        [Test]
        public async Task GetByIdAsync_ProveedorNoExiste_DevuelveFailure() {
            // arrange
            _cache.Setup(c => c.GetAsync<ResponseFunkoDto>("funko:1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ResponseFunkoDto?)null);
            _funkoRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CrearFunko(1));
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync((Proveedor?)null);

            // act
            var resultado = await _service.GetByIdAsync(1);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _cache.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<ResponseFunkoDto>(), null, It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task AddAsync_ValidacionFalla_DevuelveFailureSinTocarRepositorios() {
            // arrange
            var dto = new CreateFunkoDto("", -5m, -1, CategoriaId, ProveedorId, null);
            var fallos = new ValidationResult([new ValidationFailure("Nombre", "El nombre es obligatorio")]);

            _createValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(fallos);

            // act
            var resultado = await _service.AddAsync(dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            resultado.Error.Message.Should().Contain("El nombre es obligatorio");
            _funkoRepo.Verify(r => r.AddAsync(It.IsAny<Funko>()), Times.Never);
        }

        [Test]
        public async Task AddAsync_CategoriaNoExiste_DevuelveFailure() {
            // arrange
            var dto = new CreateFunkoDto("Goku", 20m, 5, "NoExiste", ProveedorId, null);
            _createValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _categoriaRepo.Setup(r => r.GetByIdAsync("NoExiste")).ReturnsAsync((Categoria?)null);

            // act
            var resultado = await _service.AddAsync(dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _funkoRepo.Verify(r => r.AddAsync(It.IsAny<Funko>()), Times.Never);
        }

        [TestCase(true, TestName = "AddAsync_ProveedorBorrado_DevuelveFailure")]
        [TestCase(false, TestName = "AddAsync_ProveedorNull_DevuelveFailure")]
        public async Task AddAsync_ProveedorNoDisponible_DevuelveFailure(bool borrado) {
            // arrange
            var dto = new CreateFunkoDto("Goku", 20m, 5, CategoriaId, ProveedorId, null);
            _createValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _categoriaRepo.Setup(r => r.GetByIdAsync(CategoriaId)).ReturnsAsync(CrearCategoria());
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId))
                .ReturnsAsync(borrado ? CrearProveedor(isDeleted: true) : null);

            // act
            var resultado = await _service.AddAsync(dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _funkoRepo.Verify(r => r.AddAsync(It.IsAny<Funko>()), Times.Never);
        }

        [Test]
        public async Task UpdateAsync_FunkoNoExiste_DevuelveFailureSinInvalidarCache() {
            // arrange
            var dto = new UpdateFunkoDto("Nuevo", 20m, 5, CategoriaId, ProveedorId, null);
            _updateValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _funkoRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Funko?)null);

            // act
            var resultado = await _service.UpdateAsync(99, dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _cache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task GetByNameAsync_FunkoNoExiste_DevuelveFailureNotFound() {
            // arrange
            _funkoRepo.Setup(r => r.GetByNameAsync("Desconocido")).ReturnsAsync((Funko?)null);

            // act
            var resultado = await _service.GetByNameAsync("Desconocido");

            // assert
            resultado.IsFailure.Should().BeTrue();
            _proveedorRepo.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetByNameAsync_ProveedorNoExiste_DevuelveFailure() {
            // arrange
            _funkoRepo.Setup(r => r.GetByNameAsync("Luffy")).ReturnsAsync(CrearFunko(1, "Luffy"));
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync((Proveedor?)null);

            // act
            var resultado = await _service.GetByNameAsync("Luffy");

            // assert
            resultado.IsFailure.Should().BeTrue();
        }

        [Test]
        public async Task UpdateAsync_ValidacionFalla_DevuelveFailureSinTocarRepositorios() {
            // arrange
            var dto = new UpdateFunkoDto("", -5m, -1, CategoriaId, ProveedorId, null);
            var fallos = new ValidationResult([new ValidationFailure("Nombre", "El nombre es obligatorio")]);

            _updateValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(fallos);

            // act
            var resultado = await _service.UpdateAsync(1, dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            resultado.Error.Message.Should().Contain("El nombre es obligatorio");
            _funkoRepo.Verify(r => r.GetByIdAsync(It.IsAny<long>()), Times.Never);
            _cache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task UpdateAsync_CategoriaNoExiste_DevuelveFailureSinActualizarNiInvalidarCache() {
            // arrange
            var dto = new UpdateFunkoDto("Luffy Gear 5", 29.99m, 3, "NoExiste", ProveedorId, null);
            _updateValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _funkoRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CrearFunko(1));
            _categoriaRepo.Setup(r => r.GetByIdAsync("NoExiste")).ReturnsAsync((Categoria?)null);

            // act
            var resultado = await _service.UpdateAsync(1, dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _funkoRepo.Verify(r => r.UpdateAsync(It.IsAny<Funko>()), Times.Never);
            _cache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestCase(true, TestName = "UpdateAsync_ProveedorBorrado_DevuelveFailure")]
        [TestCase(false, TestName = "UpdateAsync_ProveedorNull_DevuelveFailure")]
        public async Task UpdateAsync_ProveedorNoDisponible_DevuelveFailure(bool borrado) {
            // arrange
            var dto = new UpdateFunkoDto("Luffy Gear 5", 29.99m, 3, CategoriaId, ProveedorId, null);
            _updateValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _funkoRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CrearFunko(1));
            _categoriaRepo.Setup(r => r.GetByIdAsync(CategoriaId)).ReturnsAsync(CrearCategoria());
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId))
                .ReturnsAsync(borrado ? CrearProveedor(isDeleted: true) : null);

            // act
            var resultado = await _service.UpdateAsync(1, dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _funkoRepo.Verify(r => r.UpdateAsync(It.IsAny<Funko>()), Times.Never);
            _cache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task UpdateAsync_ActualizadoNull_DevuelveFailureSinInvalidarCache() {
            // arrange
            var dto = new UpdateFunkoDto("Luffy Gear 5", 29.99m, 3, CategoriaId, ProveedorId, null);
            _updateValidator.Setup(v => v.ValidateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            _funkoRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CrearFunko(1));
            _categoriaRepo.Setup(r => r.GetByIdAsync(CategoriaId)).ReturnsAsync(CrearCategoria());
            _proveedorRepo.Setup(r => r.GetByIdAsync(ProveedorId)).ReturnsAsync(CrearProveedor());
            _funkoRepo.Setup(r => r.UpdateAsync(It.IsAny<Funko>())).ReturnsAsync((Funko?)null);

            // act
            var resultado = await _service.UpdateAsync(1, dto);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _cache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task DeleteAsync_FunkoNoExiste_DevuelveFailureSinInvalidarCache() {
            // arrange
            _funkoRepo.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

            // act
            var resultado = await _service.DeleteAsync(99);

            // assert
            resultado.IsFailure.Should().BeTrue();
            _cache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}