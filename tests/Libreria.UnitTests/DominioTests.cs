using Libreria.Domain;

namespace Libreria.UnitTests;

public class DominioTests
{
    private static Libro Libro(int stock = 10, int minimo = 3, decimal precio = 50m) =>
        new("9780000000001", "El Principito", "Salamandra", precio, stock, minimo, categoriaId: 1, autorId: 1);

    [Fact]
    public void DescontarStock_reduce_la_cantidad_disponible()
    {
        var libro = Libro(stock: 10);

        libro.DescontarStock(4);

        Assert.Equal(6, libro.Stock);
    }

    [Fact]
    public void DescontarStock_falla_si_no_alcanza_y_no_modifica_el_stock()
    {
        var libro = Libro(stock: 2);

        Assert.Throws<ReglaNegocioException>(() => libro.DescontarStock(3));
        Assert.Equal(2, libro.Stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DescontarStock_rechaza_cantidades_no_positivas(int cantidad)
    {
        Assert.Throws<ReglaNegocioException>(() => Libro().DescontarStock(cantidad));
    }

    [Theory]
    [InlineData(4, 3, false)]
    [InlineData(3, 3, true)]
    [InlineData(0, 3, true)]
    public void BajoStock_se_activa_al_llegar_al_minimo(int stock, int minimo, bool esperado)
    {
        Assert.Equal(esperado, Libro(stock, minimo).BajoStock);
    }

    [Fact]
    public void Venta_calcula_el_total_con_el_precio_vigente_y_descuenta_stock()
    {
        var a = Libro(stock: 5, precio: 50m);
        var b = Libro(stock: 5, precio: 20.5m);

        var venta = Venta.Registrar(usuarioId: 1, clienteId: null, MetodoPago.Efectivo, [(a, 2), (b, 1)], DateTime.UtcNow);

        Assert.Equal(120.5m, venta.Total);
        Assert.Equal(3, a.Stock);
        Assert.Equal(4, b.Stock);
        Assert.Equal(2, venta.Detalles.Count);
    }

    [Fact]
    public void Venta_sin_detalles_no_se_permite()
    {
        Assert.Throws<ReglaNegocioException>(() => Venta.Registrar(1, null, MetodoPago.Qr, [], DateTime.UtcNow));
    }

    [Fact]
    public void Venta_no_acepta_un_libro_dado_de_baja()
    {
        var libro = Libro();
        libro.DarDeBaja();

        Assert.Throws<ReglaNegocioException>(
            () => Venta.Registrar(1, null, MetodoPago.Efectivo, [(libro, 1)], DateTime.UtcNow));
    }
}
