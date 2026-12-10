using FluentValidation;
using Libreria.Application;
using Libreria.Domain;

namespace Libreria.UnitTests;

public class VentaServiceTests
{
    private readonly FakeVentas _ventas = new();
    private readonly FakeLibros _libros = new();
    private readonly FakeUnitOfWork _uow = new();

    private VentaService Servicio() =>
        new(_ventas, _libros, new FakeClientes(), _uow, new RegistrarVentaValidator(), TimeProvider.System);

    private Libro Agregar(int id, int stock, decimal precio)
    {
        var libro = new Libro($"978000000000{id}", $"Libro {id}", "Editorial", precio, stock, 1, 1, 1);
        typeof(Libro).GetProperty(nameof(Libro.Id))!.SetValue(libro, id);
        _libros.Datos.Add(libro);
        return libro;
    }

    [Fact]
    public async Task Registrar_guarda_la_venta_y_descuenta_stock_una_sola_vez()
    {
        var libro = Agregar(1, stock: 5, precio: 10m);

        var venta = await Servicio().RegistrarAsync(
            new RegistrarVentaRequest(null, MetodoPago.Efectivo, [new(1, 2)]), usuarioId: 7, default);

        Assert.Equal(20m, venta.Total);
        Assert.Equal(3, libro.Stock);
        Assert.Single(_ventas.Datos);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task Registrar_suma_las_lineas_repetidas_del_mismo_libro()
    {
        Agregar(1, stock: 3, precio: 10m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio().RegistrarAsync(
            new RegistrarVentaRequest(null, MetodoPago.Qr, [new(1, 2), new(1, 2)]), 7, default));

        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Registrar_con_un_libro_inexistente_no_guarda_nada()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => Servicio().RegistrarAsync(
            new RegistrarVentaRequest(null, MetodoPago.Qr, [new(99, 1)]), 7, default));

        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Registrar_valida_la_peticion()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Servicio().RegistrarAsync(
            new RegistrarVentaRequest(null, MetodoPago.Efectivo, []), 7, default));
    }
}
