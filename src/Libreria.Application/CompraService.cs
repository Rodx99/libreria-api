using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class CompraService(
    ICompraRepository compras,
    IProveedorRepository proveedores,
    ILibroRepository libros,
    IUnitOfWork uow,
    IValidator<RegistrarCompraRequest> validadorCompra,
    IValidator<CrearProveedorRequest> validadorProveedor,
    IValidator<FiltroCompras> validadorFiltro,
    TimeProvider reloj)
{
    public async Task<IReadOnlyList<ProveedorResponse>> ProveedoresAsync(CancellationToken ct) =>
        (await proveedores.ListarAsync(ct)).Select(ProveedorResponse.De).ToList();

    public async Task<ProveedorResponse> CrearProveedorAsync(CrearProveedorRequest r, CancellationToken ct)
    {
        await validadorProveedor.ValidateAndThrowAsync(r, ct);
        var nombre = r.Nombre.Trim();
        if (await proveedores.ExisteNombreAsync(nombre, ct))
            throw new ConflictoException($"Ya existe el proveedor '{nombre}'.");

        var proveedor = new Proveedor(nombre, r.Correo, r.Telefono);
        proveedores.Agregar(proveedor);
        await uow.GuardarCambiosAsync(ct);
        return ProveedorResponse.De(proveedor);
    }

    public async Task<CompraResponse> RegistrarAsync(RegistrarCompraRequest r, int usuarioId, CancellationToken ct)
    {
        await validadorCompra.ValidateAndThrowAsync(r, ct);

        if (!await proveedores.ExisteAsync(r.ProveedorId, ct))
            throw new NoEncontradoException($"No existe el proveedor {r.ProveedorId}.");

        var ids = r.Lineas.Select(l => l.LibroId).Distinct().ToList();
        var encontrados = (await libros.ObtenerPorIdsAsync(ids, ct)).ToDictionary(l => l.Id);

        // Las líneas repetidas se conservan: el mismo libro puede llegar con costos distintos.
        var lineas = r.Lineas.Select(l => encontrados.TryGetValue(l.LibroId, out var libro)
            ? (libro, l.Cantidad, l.CostoUnitario)
            : throw new NoEncontradoException($"No existe el libro {l.LibroId}.")).ToList();

        var compra = Compra.Registrar(r.ProveedorId, usuarioId, lineas, reloj.GetUtcNow().UtcDateTime);
        compras.Agregar(compra);
        await uow.GuardarCambiosAsync(ct);

        return await ObtenerAsync(compra.Id, ct);
    }

    public async Task<CompraResponse> ObtenerAsync(int id, CancellationToken ct) =>
        CompraResponse.De(await compras.ObtenerAsync(id, ct)
            ?? throw new NoEncontradoException($"No existe la compra {id}."));

    public async Task<PaginaResult<CompraResponse>> BuscarAsync(FiltroCompras filtro, CancellationToken ct)
    {
        await validadorFiltro.ValidateAndThrowAsync(filtro, ct);
        var pagina = await compras.BuscarAsync(filtro, ct);
        return new(pagina.Items.Select(CompraResponse.De).ToList(), pagina.Total, pagina.Page, pagina.PageSize);
    }
}
