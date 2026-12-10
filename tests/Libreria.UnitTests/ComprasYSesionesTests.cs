using Libreria.Domain;

namespace Libreria.UnitTests;

public class ComprasYSesionesTests
{
    private static Libro Libro(int stock = 5) => new("9780000000001", "Libro", "Editorial", 50m, stock, 1, 1, 1);

    [Fact]
    public void Compra_suma_stock_y_calcula_el_total_con_el_costo()
    {
        var libro = Libro(stock: 2);

        var compra = Compra.Registrar(proveedorId: 1, usuarioId: 1, [(libro, 10, 30.5m)], DateTime.UtcNow);

        Assert.Equal(12, libro.Stock);
        Assert.Equal(305m, compra.Total);
        Assert.Equal(50m, libro.Precio);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(5, 0)]
    public void Compra_rechaza_cantidad_o_costo_no_positivos(int cantidad, int costo)
    {
        var libro = Libro();

        Assert.Throws<ReglaNegocioException>(
            () => Compra.Registrar(1, 1, [(libro, cantidad, costo)], DateTime.UtcNow));
        Assert.Equal(5, libro.Stock);
    }

    [Fact]
    public void Compra_sin_lineas_o_de_un_libro_dado_de_baja_no_se_permite()
    {
        var baja = Libro();
        baja.DarDeBaja();

        Assert.Throws<ReglaNegocioException>(() => Compra.Registrar(1, 1, [], DateTime.UtcNow));
        Assert.Throws<ReglaNegocioException>(() => Compra.Registrar(1, 1, [(baja, 1, 1m)], DateTime.UtcNow));
    }

    [Fact]
    public void RefreshToken_deja_de_estar_activo_al_expirar_o_revocarse()
    {
        var ahora = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var token = new RefreshToken(1, "hash", ahora.AddDays(7));

        Assert.True(token.EstaActivo(ahora));
        Assert.False(token.EstaActivo(ahora.AddDays(7)));

        token.Revocar(ahora);
        Assert.False(token.EstaActivo(ahora));
    }
}
