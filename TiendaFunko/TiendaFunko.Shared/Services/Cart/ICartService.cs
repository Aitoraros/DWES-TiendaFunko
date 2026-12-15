using TiendaFunko.Shared.Dtos.Funkos;
using TiendaFunko.Shared.Models.Cart;

namespace TiendaFunko.Shared.Services.Cart;

/// <summary>
/// Carrito de la compra guardado en la sesión del navegador, con una clave por usuario:
/// cada cuenta tiene el suyo aunque comparta navegador con otra.
/// No hay base de datos detrás: lo que se escriba en la sesión muere cuando muere esa sesión.
/// </summary>
public interface ICartService
{
    /// <summary>Líneas que hay ahora en la sesión.</summary>
    IReadOnlyList<CartLine> GetLines();

    /// <summary>Añade una unidad del funko; si ya estaba, sube la cantidad.</summary>
    CartLine Add(ResponseFunkoDto funko);

    /// <summary>Quita la línea entera del funko indicado.</summary>
    bool Remove(long funkoId);

    /// <summary>Vacía el carrito entero: borra la clave de la sesión.</summary>
    void Clear();

    /// <summary>Unidades totales en el carrito (para el indicador del layout).</summary>
    int TotalUnits { get; }
}
