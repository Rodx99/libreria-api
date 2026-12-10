using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class VentaService(
    IVentaRepository ventas,
    ILibroRepository libros,
    IClienteRepository clientes,
    IUnitOfWork uow,
    IValidator<RegistrarVentaRequest> validador,
    TimeProvider reloj)
{
    public async Task<VentaResponse> RegistrarAsync(RegistrarVentaRequest r, int usuarioId, CancellationToken ct)
    {
        await validador.ValidateAndThrowAsync(r, ct);

        if (r.ClienteId is { } clienteId && !await clientes.ExisteAsync(clienteId, ct))
            throw new NoEncontradoException($"No existe el cliente {clienteId}.");

        var cantidades = r.Lineas.GroupBy(l => l.LibroId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Cantidad));
        var encontrados = (await libros.ObtenerPorIdsAsync(cantidades.Keys, ct)).ToDictionary(l => l.Id);

        var lineas = cantidades.Select(c => encontrados.TryGetValue(c.Key, out var libro)
            ? (libro, c.Value)
            : throw new NoEncontradoException($"No existe el libro {c.Key}.")).ToList();

        var venta = Venta.Registrar(usuarioId, r.ClienteId, r.MetodoPago, lineas, reloj.GetUtcNow().UtcDateTime);
        ventas.Agregar(venta);

        // Venta, detalles y descuento de stock se guardan juntos o no se guarda nada.
        await uow.GuardarCambiosAsync(ct);

        return await ObtenerAsync(venta.Id, ct);
    }

    public async Task<VentaResponse> ObtenerAsync(int id, CancellationToken ct) =>
        VentaResponse.De(await ventas.ObtenerAsync(id, ct)
            ?? throw new NoEncontradoException($"No existe la venta {id}."));
}
