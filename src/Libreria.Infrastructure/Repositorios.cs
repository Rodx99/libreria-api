using Libreria.Application;
using Libreria.Domain;
using Microsoft.EntityFrameworkCore;

namespace Libreria.Infrastructure;

internal sealed class LibroRepository(LibreriaDbContext db) : ILibroRepository
{
    private IQueryable<Libro> Activos =>
        db.Libros.Include(l => l.Autor).Include(l => l.Categoria).Where(l => l.Activo);

    public Task<Libro?> ObtenerAsync(int id, CancellationToken ct) => Activos.FirstOrDefaultAsync(l => l.Id == id, ct);

    // Incluye los dados de baja para que el dominio pueda explicar por qué no se venden.
    public async Task<IReadOnlyList<Libro>> ObtenerPorIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        await db.Libros.Where(l => ids.Contains(l.Id)).ToListAsync(ct);

    public async Task<PaginaResult<Libro>> BuscarAsync(FiltroLibros f, CancellationToken ct)
    {
        var consulta = Activos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(f.Categoria))
            consulta = consulta.Where(l => EF.Functions.ILike(l.Categoria!.Nombre, Literal(f.Categoria), @"\"));

        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var patron = $"%{Literal(f.Q.Trim())}%";
            consulta = consulta.Where(l => EF.Functions.ILike(l.Titulo, patron, @"\")
                || EF.Functions.ILike(l.Autor!.Nombre, patron, @"\") || l.Isbn == f.Q);
        }

        var total = await consulta.CountAsync(ct);
        var items = await consulta.OrderBy(l => l.Titulo).ThenBy(l => l.Id)
            .Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToListAsync(ct);

        return new(items, total, f.Page, f.PageSize);
    }

    public async Task<IReadOnlyList<Libro>> BajoStockAsync(CancellationToken ct) =>
        await Activos.AsNoTracking().Where(l => l.Stock <= l.StockMinimo)
            .OrderBy(l => l.Stock).ThenBy(l => l.Titulo).ToListAsync(ct);

    public Task<bool> ExisteIsbnAsync(string isbn, int? exceptoId, CancellationToken ct) =>
        db.Libros.AnyAsync(l => l.Isbn == isbn && l.Id != exceptoId, ct);

    public void Agregar(Libro libro) => db.Libros.Add(libro);

    private static string Literal(string texto) =>
        texto.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}

internal sealed class VentaRepository(LibreriaDbContext db) : IVentaRepository
{
    public Task<Venta?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Ventas.Include(v => v.Cliente).Include(v => v.Detalles).ThenInclude(d => d.Libro)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

    public void Agregar(Venta venta) => db.Ventas.Add(venta);
}

internal sealed class ClienteRepository(LibreriaDbContext db) : IClienteRepository
{
    private const int MaxListado = 200;

    public Task<bool> ExisteAsync(int id, CancellationToken ct) => db.Clientes.AnyAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken ct) =>
        await db.Clientes.AsNoTracking().OrderBy(c => c.Nombre).Take(MaxListado).ToListAsync(ct);

    public void Agregar(Cliente cliente) => db.Clientes.Add(cliente);
}

internal sealed class CatalogoRepository(LibreriaDbContext db) : ICatalogoRepository
{
    private const int MaxListado = 200;

    public async Task<IReadOnlyList<Autor>> AutoresAsync(CancellationToken ct) =>
        await db.Autores.AsNoTracking().OrderBy(a => a.Nombre).Take(MaxListado).ToListAsync(ct);

    public async Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct) =>
        await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).Take(MaxListado).ToListAsync(ct);

    public Task<bool> ExisteAutorAsync(int id, CancellationToken ct) => db.Autores.AnyAsync(a => a.Id == id, ct);
    public Task<bool> ExisteCategoriaAsync(int id, CancellationToken ct) => db.Categorias.AnyAsync(c => c.Id == id, ct);

    public Task<bool> ExisteNombreCategoriaAsync(string nombre, CancellationToken ct) =>
        db.Categorias.AnyAsync(c => c.Nombre.ToLower() == nombre.ToLower(), ct);

    public void Agregar(Autor autor) => db.Autores.Add(autor);
    public void Agregar(Categoria categoria) => db.Categorias.Add(categoria);
}

internal sealed class UsuarioRepository(LibreriaDbContext db) : IUsuarioRepository
{
    public Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo, ct);
}

internal sealed class ReporteRepository(LibreriaDbContext db) : IReporteRepository
{
    public async Task<ResumenVentas> VentasAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct)
    {
        var ventas = db.Ventas.Where(v => v.Fecha >= desdeUtc && v.Fecha < hastaUtc);

        var cantidad = await ventas.CountAsync(ct);
        var total = await ventas.SumAsync(v => v.Total, ct);
        var unidades = await ventas.SelectMany(v => v.Detalles).SumAsync(d => d.Cantidad, ct);

        return new(cantidad, unidades, total);
    }

    public async Task<IReadOnlyList<LibroMasVendido>> TopLibrosAsync(int n, CancellationToken ct)
    {
        var filas = await db.DetallesVenta
            .GroupBy(d => new { d.LibroId, d.Libro!.Titulo })
            .Select(g => new
            {
                g.Key.LibroId,
                g.Key.Titulo,
                Unidades = g.Sum(d => d.Cantidad),
                Total = g.Sum(d => d.PrecioUnitario * d.Cantidad)
            })
            .OrderByDescending(x => x.Unidades).ThenBy(x => x.LibroId)
            .Take(n).ToListAsync(ct);

        return filas.Select(x => new LibroMasVendido(x.LibroId, x.Titulo, x.Unidades, x.Total)).ToList();
    }

    public async Task<IReadOnlyList<ClienteFrecuente>> ClientesFrecuentesAsync(int n, CancellationToken ct)
    {
        var filas = await db.Ventas.Where(v => v.ClienteId != null)
            .GroupBy(v => new { v.ClienteId, v.Cliente!.Nombre })
            .Select(g => new { g.Key.ClienteId, g.Key.Nombre, Compras = g.Count(), Total = g.Sum(v => v.Total) })
            .OrderByDescending(x => x.Compras).ThenByDescending(x => x.Total)
            .Take(n).ToListAsync(ct);

        return filas.Select(x => new ClienteFrecuente(x.ClienteId!.Value, x.Nombre, x.Compras, x.Total)).ToList();
    }
}
