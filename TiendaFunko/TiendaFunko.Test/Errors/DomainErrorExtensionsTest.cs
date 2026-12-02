using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using TiendaFunko.Shared.Errors.Auth;
using TiendaFunko.Shared.Errors.Common;
using TiendaFunko.Shared.Errors.Models;

namespace TiendaFunko.Test.Errors;

[TestFixture]
[TestOf(typeof(DomainErrorExtensions))]
public class DomainErrorExtensionsTest {

    private static IEnumerable<TestCaseData> CasosHttp() {
        yield return new TestCaseData(ModelErrors.NotFound("1"), 404, typeof(NotFoundObjectResult))
            .SetName("ToHttpResult_NotFound_Devuelve404");
        yield return new TestCaseData(ModelErrors.CategoriaNotFound("Cat1"), 404, typeof(NotFoundObjectResult))
            .SetName("ToHttpResult_CategoriaNotFound_Devuelve404");
        yield return new TestCaseData(ModelErrors.ProveedorNotFound("Prov1"), 404, typeof(NotFoundObjectResult))
            .SetName("ToHttpResult_ProveedorNotFound_Devuelve404");
        yield return new TestCaseData(new AuthError.UserNotFound(1), 404, typeof(NotFoundObjectResult))
            .SetName("ToHttpResult_UserNotFound_Devuelve404");
        yield return new TestCaseData(ModelErrors.Validation("nombre inválido"), 400, typeof(BadRequestObjectResult))
            .SetName("ToHttpResult_Validation_Devuelve400");
        yield return new TestCaseData(new AuthError.CreationFailed("fallo BD"), 400, typeof(BadRequestObjectResult))
            .SetName("ToHttpResult_CreationFailed_Devuelve400");
        yield return new TestCaseData(new AuthError.Unauthorized(), 401, typeof(UnauthorizedObjectResult))
            .SetName("ToHttpResult_Unauthorized_Devuelve401");
        yield return new TestCaseData(ModelErrors.FunkoAsociado(), 409, typeof(ConflictObjectResult))
            .SetName("ToHttpResult_FunkoAsociado_Devuelve409");
        yield return new TestCaseData(new AuthError.Conflict("a@b.com"), 409, typeof(ConflictObjectResult))
            .SetName("ToHttpResult_Conflict_Devuelve409");
    }

    [TestCaseSource(nameof(CasosHttp))]
    public void ToHttpResult_ErrorConocido_DevuelveStatusCodeYTipoCorrectos(
        DomainError error, int statusCodeEsperado, Type tipoEsperado) {
        // act
        var resultado = error.ToHttpResult();

        // assert
        resultado.Should().BeOfType(tipoEsperado);
        resultado.Should().BeAssignableTo<ObjectResult>()
            .Which.StatusCode.Should().Be(statusCodeEsperado);
    }

    [Test]
    public void ToHttpResult_ErrorDesconocido_Devuelve500() {
        // arrange
        DomainError errorDesconocido = new ErrorPrueba("algo raro");

        // act
        var resultado = errorDesconocido.ToHttpResult();

        // assert
        resultado.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(500);
    }

    private sealed record ErrorPrueba(string Message) : DomainError(Message);
}
