using Libreria.Domain;

namespace Libreria.UnitTests;

public class AjusteInventarioTests
{
    private static Libro Libro(int stock = 5) => new("9780000000001", "Libro", "Editorial", 50m, stock, 1, 1, 1);

    [Fact]
    public void Ajuste_negativo_resta_stock_y_guarda_antes_y_despues()
    {
        var libro = Libro(stock: 5);

        var ajuste = AjusteInventario.Registrar(libro, -2, MotivoAjuste.Danado, "Mojados", usuarioId: 1, DateTime.UtcNow);

        Assert.Equal(3, libro.Stock);
        Assert.Equal(5, ajuste.StockAnterior);
        Assert.Equal(3, ajuste.StockNuevo);
        Assert.Equal(-2, ajuste.Cantidad);
    }

    [Fact]
    public void Conteo_fisico_puede_sumar_stock()
    {
        var libro = Libro(stock: 5);

        var ajuste = AjusteInventario.Registrar(libro, 3, MotivoAjuste.ConteoFisico, null, 1, DateTime.UtcNow);

        Assert.Equal(8, libro.Stock);
        Assert.Equal(8, ajuste.StockNuevo);
    }

    [Theory]
    [InlineData(MotivoAjuste.Danado)]
    [InlineData(MotivoAjuste.Perdida)]
    public void Dano_o_perdida_no_pueden_sumar_stock(MotivoAjuste motivo)
    {
        var libro = Libro(stock: 5);

        Assert.Throws<ReglaNegocioException>(() => AjusteInventario.Registrar(libro, 1, motivo, null, 1, DateTime.UtcNow));
        Assert.Equal(5, libro.Stock);
    }

    [Fact]
    public void No_se_puede_dejar_el_stock_en_negativo_ni_ajustar_cero()
    {
        var libro = Libro(stock: 2);

        Assert.Throws<ReglaNegocioException>(
            () => AjusteInventario.Registrar(libro, -3, MotivoAjuste.Perdida, null, 1, DateTime.UtcNow));
        Assert.Throws<ReglaNegocioException>(
            () => AjusteInventario.Registrar(libro, 0, MotivoAjuste.ConteoFisico, null, 1, DateTime.UtcNow));
        Assert.Equal(2, libro.Stock);
    }

    [Fact]
    public void Otro_motivo_exige_una_observacion()
    {
        var libro = Libro();

        Assert.Throws<ReglaNegocioException>(
            () => AjusteInventario.Registrar(libro, -1, MotivoAjuste.Otro, "  ", 1, DateTime.UtcNow));
        Assert.Equal(5, libro.Stock);
    }

    [Fact]
    public void No_se_ajusta_un_libro_dado_de_baja()
    {
        var libro = Libro();
        libro.DarDeBaja();

        Assert.Throws<ReglaNegocioException>(
            () => AjusteInventario.Registrar(libro, -1, MotivoAjuste.Perdida, null, 1, DateTime.UtcNow));
    }
}
