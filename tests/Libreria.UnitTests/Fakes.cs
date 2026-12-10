using Libreria.Application;
using Libreria.Domain;

namespace Libreria.UnitTests;

internal sealed class FakeLibros : ILibroRepository
{
    public List<Libro> Datos { get; } = [];

    public Task<Libro?> ObtenerAsync(int id, CancellationToken ct) =>
        Task.FromResult(Datos.FirstOrDefault(l => l.Id == id && l.Activo));

    public Task<IReadOnlyList<Libro>> ObtenerPorIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Libro>>(Datos.Where(l => ids.Contains(l.Id)).ToList());

    public Task<PaginaResult<Libro>> BuscarAsync(FiltroLibros filtro, CancellationToken ct) =>
        Task.FromResult(new PaginaResult<Libro>(Datos, Datos.Count, filtro.Page, filtro.PageSize));

    public Task<IReadOnlyList<Libro>> BajoStockAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Libro>>(Datos.Where(l => l.BajoStock).ToList());

    public Task<bool> ExisteIsbnAsync(string isbn, int? exceptoId, CancellationToken ct) =>
        Task.FromResult(Datos.Any(l => l.Isbn == isbn && l.Id != exceptoId));

    public void Agregar(Libro libro) => Datos.Add(libro);
}

internal sealed class FakeVentas : IVentaRepository
{
    public List<Venta> Datos { get; } = [];
    public Task<Venta?> ObtenerAsync(int id, CancellationToken ct) =>
        Task.FromResult(Datos.FirstOrDefault(v => v.Id == id));
    public void Agregar(Venta venta) => Datos.Add(venta);
}

internal sealed class FakeClientes : IClienteRepository
{
    public Task<bool> ExisteAsync(int id, CancellationToken ct) => Task.FromResult(id == 1);
    public Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Cliente>>([]);
    public void Agregar(Cliente cliente) { }
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Guardados { get; private set; }
    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        Guardados++;
        return Task.CompletedTask;
    }
}
