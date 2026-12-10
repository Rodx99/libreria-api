using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class LibroService(
    ILibroRepository libros,
    ICatalogoRepository catalogo,
    IUnitOfWork uow,
    IValidator<CrearLibroRequest> validadorAlta,
    IValidator<ActualizarLibroRequest> validadorEdicion,
    IValidator<FiltroLibros> validadorFiltro)
{
    public async Task<PaginaResult<LibroResponse>> BuscarAsync(FiltroLibros filtro, CancellationToken ct)
    {
        await validadorFiltro.ValidateAndThrowAsync(filtro, ct);
        var pagina = await libros.BuscarAsync(filtro, ct);
        return new(pagina.Items.Select(LibroResponse.De).ToList(), pagina.Total, pagina.Page, pagina.PageSize);
    }

    public async Task<LibroResponse> ObtenerAsync(int id, CancellationToken ct) =>
        LibroResponse.De(await BuscarPorIdAsync(id, ct));

    public async Task<IReadOnlyList<LibroResponse>> AlertasAsync(CancellationToken ct) =>
        (await libros.BajoStockAsync(ct)).Select(LibroResponse.De).ToList();

    public async Task<LibroResponse> CrearAsync(CrearLibroRequest r, CancellationToken ct)
    {
        await validadorAlta.ValidateAndThrowAsync(r, ct);
        await ValidarReferenciasAsync(r, null, ct);
        var libro = new Libro(r.Isbn, r.Titulo.Trim(), r.Editorial.Trim(), r.Precio, r.Stock, r.StockMinimo,
            r.CategoriaId, r.AutorId);
        libros.Agregar(libro);
        await uow.GuardarCambiosAsync(ct);
        return await ObtenerAsync(libro.Id, ct);
    }

    public async Task<LibroResponse> ActualizarAsync(int id, ActualizarLibroRequest r, CancellationToken ct)
    {
        var libro = await BuscarPorIdAsync(id, ct);
        await validadorEdicion.ValidateAndThrowAsync(r, ct);
        await ValidarReferenciasAsync(r, id, ct);
        libro.Actualizar(r.Isbn, r.Titulo.Trim(), r.Editorial.Trim(), r.Precio, r.StockMinimo,
            r.CategoriaId, r.AutorId);
        await uow.GuardarCambiosAsync(ct);
        return await ObtenerAsync(id, ct);
    }

    /// <summary>Baja lógica: el libro sigue existiendo para el historial de ventas.</summary>
    public async Task DarDeBajaAsync(int id, CancellationToken ct)
    {
        var libro = await BuscarPorIdAsync(id, ct);
        libro.DarDeBaja();
        await uow.GuardarCambiosAsync(ct);
    }

    private async Task<Libro> BuscarPorIdAsync(int id, CancellationToken ct) =>
        await libros.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el libro {id}.");

    private async Task ValidarReferenciasAsync(IDatosLibro r, int? id, CancellationToken ct)
    {
        if (!await catalogo.ExisteCategoriaAsync(r.CategoriaId, ct))
            throw new NoEncontradoException($"No existe la categoría {r.CategoriaId}.");
        if (!await catalogo.ExisteAutorAsync(r.AutorId, ct))
            throw new NoEncontradoException($"No existe el autor {r.AutorId}.");
        if (await libros.ExisteIsbnAsync(r.Isbn, id, ct))
            throw new ConflictoException($"Ya hay un libro con el ISBN {r.Isbn}.");
    }
}
