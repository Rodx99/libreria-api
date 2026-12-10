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

    public Task<Usuario?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<bool> EstaActivoAsync(int id, CancellationToken ct) =>
        db.Usuarios.AnyAsync(u => u.Id == id && u.Activo, ct);

    public async Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct) =>
        await db.Usuarios.AsNoTracking().OrderBy(u => u.Correo).Take(200).ToListAsync(ct);

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);
}

internal sealed class RefreshTokenRepository(LibreriaDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> ObtenerPorHashAsync(string hash, CancellationToken ct) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.Hash == hash, ct);

    public async Task<IReadOnlyList<RefreshToken>> SinRevocarAsync(int usuarioId, CancellationToken ct) =>
        await db.RefreshTokens.Where(t => t.UsuarioId == usuarioId && t.RevocadoUtc == null).ToListAsync(ct);

    public Task EliminarExpiradosAsync(int usuarioId, DateTime ahoraUtc, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.UsuarioId == usuarioId && t.ExpiraUtc <= ahoraUtc).ExecuteDeleteAsync(ct);

    public void Agregar(RefreshToken token) => db.RefreshTokens.Add(token);
}

internal sealed class ProveedorRepository(LibreriaDbContext db) : IProveedorRepository
{
    public Task<bool> ExisteAsync(int id, CancellationToken ct) => db.Proveedores.AnyAsync(p => p.Id == id, ct);

    public Task<bool> ExisteNombreAsync(string nombre, CancellationToken ct) =>
        db.Proveedores.AnyAsync(p => p.Nombre.ToLower() == nombre.ToLower(), ct);

    public async Task<IReadOnlyList<Proveedor>> ListarAsync(CancellationToken ct) =>
        await db.Proveedores.AsNoTracking().OrderBy(p => p.Nombre).Take(200).ToListAsync(ct);

    public void Agregar(Proveedor proveedor) => db.Proveedores.Add(proveedor);
}

internal sealed class CompraRepository(LibreriaDbContext db) : ICompraRepository
{
    private IQueryable<Compra> Completas =>
        db.Compras.Include(c => c.Proveedor).Include(c => c.Detalles).ThenInclude(d => d.Libro);

    public Task<Compra?> ObtenerAsync(int id, CancellationToken ct) => Completas.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<PaginaResult<Compra>> BuscarAsync(FiltroCompras f, CancellationToken ct)
    {
        var consulta = Completas.AsNoTracking();
        if (f.ProveedorId is { } proveedorId) consulta = consulta.Where(c => c.ProveedorId == proveedorId);

        var total = await consulta.CountAsync(ct);
        var items = await consulta.OrderByDescending(c => c.Fecha).ThenByDescending(c => c.Id)
            .Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToListAsync(ct);

        return new(items, total, f.Page, f.PageSize);
    }

    public void Agregar(Compra compra) => db.Compras.Add(compra);
}

internal sealed class AjusteInventarioRepository(LibreriaDbContext db) : IAjusteInventarioRepository
{
    public async Task<PaginaResult<AjusteInventario>> BuscarAsync(FiltroAjustes f, CancellationToken ct)
    {
        var consulta = db.AjustesInventario.Include(a => a.Libro).AsNoTracking();
        if (f.LibroId is { } libroId) consulta = consulta.Where(a => a.LibroId == libroId);

        var total = await consulta.CountAsync(ct);
        var items = await consulta.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id)
            .Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToListAsync(ct);

        return new(items, total, f.Page, f.PageSize);
    }

    public void Agregar(AjusteInventario ajuste) => db.AjustesInventario.Add(ajuste);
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
