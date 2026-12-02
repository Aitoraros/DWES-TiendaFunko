using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using TiendaFunko.Shared.Storage;

namespace TiendaFunko.Test.Storage;

[TestFixture]
[TestOf(typeof(FunkoImageStorage))]
public class FunkoImageStorageTest {

    private static IFormFile CrearArchivoFalso(string fileName, long sizeBytes) {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes("contenido-falso"));
        var mock = new Mock<IFormFile>();
        mock.Setup(f => f.FileName).Returns(fileName);
        mock.Setup(f => f.Length).Returns(sizeBytes);
        mock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns((Stream target, CancellationToken ct) => {
                stream.Position = 0;
                return stream.CopyToAsync(target, ct);
            });
        return mock.Object;
    }

    [TestFixture]
    public class CasosValidos {

        private string _tempRoot = null!;
        private string _razorPagesRoot = null!;
        private string _expectedStorageDir = null!;
        private FunkoImageStorage _storage = null!;

        [SetUp]
        public void SetUp() {
            _tempRoot = Path.Combine(Path.GetTempPath(), $"funko_storage_test_{Guid.NewGuid():N}");
            _razorPagesRoot = Path.Combine(_tempRoot, "TiendaFunko.RazorPages");
            var wwwroot = Path.Combine(_razorPagesRoot, "wwwroot");
            Directory.CreateDirectory(wwwroot
            );

            _expectedStorageDir = Path.GetFullPath(
                Path.Combine(wwwroot, "images", "funkos"));

            var envMock = new Mock<IWebHostEnvironment>();
            envMock.Setup(e => e.ContentRootPath).Returns(_razorPagesRoot);
            envMock.Setup(e => e.WebRootPath).Returns(wwwroot);

            _storage = new FunkoImageStorage(envMock.Object);
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_tempRoot)) {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }

        [TestCase("foto.jpg", ".jpg")]
        [TestCase("foto.JPEG", ".jpeg")]
        [TestCase("foto.png", ".png")]
        [TestCase("foto.gif", ".gif")]
        [TestCase("foto.webp", ".webp")]
        public async Task SaveAsync_ExtensionPermitida_GuardaArchivoYDevuelveUrlPublica(
            string nombreOriginal, string extensionEsperada) {
            // arrange
            var archivo = CrearArchivoFalso(nombreOriginal, 1024);

            // act
            var urlPublica = await _storage.SaveAsync(archivo);

            // assert
            urlPublica.Should().StartWith($"{FunkoImageStorage.PublicBasePath}/");
            urlPublica.Should().EndWith(extensionEsperada);

            var nombreGuardado = Path.GetFileName(urlPublica);
            var rutaFisica = Path.Combine(_expectedStorageDir, nombreGuardado);
            File.Exists(rutaFisica).Should().BeTrue();
        }

        [Test]
        public async Task SaveAsync_TamanoExactoCincoMegas_GuardaCorrectamente() {
            // arrange
            const long cincoMegas = 5 * 1024 * 1024;
            var archivo = CrearArchivoFalso("limite.png", cincoMegas);

            // act
            var urlPublica = await _storage.SaveAsync(archivo);

            // assert
            var rutaFisica = Path.Combine(_expectedStorageDir, Path.GetFileName(urlPublica));
            File.Exists(rutaFisica).Should().BeTrue();
        }

        [Test]
        public async Task Delete_UrlDeNuestroStorage_EliminaElArchivoFisico() {
            // arrange
            var urlPublica = await _storage.SaveAsync(CrearArchivoFalso("borrar.png", 512));
            var rutaFisica = Path.Combine(_expectedStorageDir, Path.GetFileName(urlPublica));
            File.Exists(rutaFisica).Should().BeTrue();

            // act
            _storage.Delete(urlPublica);

            // assert
            File.Exists(rutaFisica).Should().BeFalse();
        }

        [Test]
        public void Delete_UrlLegacyStorage_EliminaElArchivoFisico() {
            // arrange
            var legacyDir = Path.GetFullPath(Path.Combine(
                _razorPagesRoot, "..", "TiendaFunko.Shared", "Storage", "funkos"));
            Directory.CreateDirectory(legacyDir);
            var rutaLegacy = Path.Combine(legacyDir, "legacy.png");
            File.WriteAllText(rutaLegacy, "contenido");

            // act
            _storage.Delete("/storage/funkos/legacy.png");

            // assert
            File.Exists(rutaLegacy).Should().BeFalse();
        }
    }

    [TestFixture]
    public class CasosInvalidos {

        private string _tempRoot = null!;
        private string _razorPagesRoot = null!;
        private string _expectedStorageDir = null!;
        private FunkoImageStorage _storage = null!;

        [SetUp]
        public void SetUp() {
            _tempRoot = Path.Combine(Path.GetTempPath(), $"funko_storage_inv_{Guid.NewGuid():N}");
            _razorPagesRoot = Path.Combine(_tempRoot, "TiendaFunko.RazorPages");
            var wwwroot = Path.Combine(_razorPagesRoot, "wwwroot");
            Directory.CreateDirectory(wwwroot);

            _expectedStorageDir = Path.GetFullPath(
                Path.Combine(wwwroot, "images", "funkos"));

            var envMock = new Mock<IWebHostEnvironment>();
            envMock.Setup(e => e.ContentRootPath).Returns(_razorPagesRoot);
            envMock.Setup(e => e.WebRootPath).Returns(wwwroot);

            _storage = new FunkoImageStorage(envMock.Object);
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_tempRoot)) {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }

        [TestCase("virus.exe")]
        [TestCase("documento.pdf")]
        [TestCase("archivo.bmp")]
        [TestCase("sin_extension")]
        public async Task SaveAsync_ExtensionNoPermitida_LanzaInvalidDataException(string nombreArchivo) {
            // arrange
            var archivo = CrearArchivoFalso(nombreArchivo, 1024);

            // act
            var act = () => _storage.SaveAsync(archivo);

            // assert
            await act.Should().ThrowAsync<InvalidDataException>()
                .WithMessage("*Formato de imagen no válido*");
        }

        [Test]
        public async Task SaveAsync_SuperaCincoMegas_LanzaInvalidDataException() {
            // arrange
            const long masDeCincoMegas = (5 * 1024 * 1024) + 1;
            var archivo = CrearArchivoFalso("gigante.jpg", masDeCincoMegas);

            // act
            var act = () => _storage.SaveAsync(archivo);

            // assert
            await act.Should().ThrowAsync<InvalidDataException>()
                .WithMessage("*no puede superar los 5 MB*");
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("/images/default-image.jpg")]
        [TestCase("https://externo.com/foto.png")]
        [TestCase("/storage/funkos/no-existe.png")]
        public async Task Delete_UrlExternaNulaOInexistente_NoBorraArchivosExistentesNiLanzaError(string? url) {
            // arrange
            var urlGuardada = await _storage.SaveAsync(CrearArchivoFalso("intacto.png", 256));
            var rutaIntacta = Path.Combine(_expectedStorageDir, Path.GetFileName(urlGuardada));

            // act
            var act = () => _storage.Delete(url);

            // assert
            act.Should().NotThrow();
            File.Exists(rutaIntacta).Should().BeTrue();
        }
    }
}