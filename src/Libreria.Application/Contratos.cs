using Libreria.Domain;

namespace Libreria.Application;

public interface ILibroRepository
{
    /// <summary>Solo libros activos, con autor y categoría.</summary>
    Task<Libro?> ObtenerAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Libro>> ObtenerPorIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
    Task<PaginaResult<Libro>> BuscarAsync(FiltroLibros filtro, CancellationToken ct);
    Task<IReadOnlyList<Libro>> BajoStockAsync(CancellationToken ct);
    Task<bool> ExisteIsbnAsync(string isbn, int? exceptoId, CancellationToken ct);
    void Agregar(Libro libro);
}

public interface IVentaRepository
{
    Task<Venta?> ObtenerAsync(int id, CancellationToken ct);
    void Agregar(Venta venta);
}

public interface IClienteRepository
{
    Task<bool> ExisteAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken ct);
    void Agregar(Cliente cliente);
}

public interface ICatalogoRepository
{
    Task<IReadOnlyList<Autor>> AutoresAsync(CancellationToken ct);
    Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct);
    Task<bool> ExisteAutorAsync(int id, CancellationToken ct);
    Task<bool> ExisteCategoriaAsync(int id, CancellationToken ct);
    Task<bool> ExisteNombreCategoriaAsync(string nombre, CancellationToken ct);
    void Agregar(Autor autor);
    void Agregar(Categoria categoria);
}

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct);
    Task<Usuario?> ObtenerAsync(int id, CancellationToken ct);
    Task<bool> EstaActivoAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct);
    void Agregar(Usuario usuario);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> ObtenerPorHashAsync(string hash, CancellationToken ct);
    Task<IReadOnlyList<RefreshToken>> SinRevocarAsync(int usuarioId, CancellationToken ct);
    Task EliminarExpiradosAsync(int usuarioId, DateTime ahoraUtc, CancellationToken ct);
    void Agregar(RefreshToken token);
}

public interface IProveedorRepository
{
    Task<bool> ExisteAsync(int id, CancellationToken ct);
    Task<bool> ExisteNombreAsync(string nombre, CancellationToken ct);
    Task<IReadOnlyList<Proveedor>> ListarAsync(CancellationToken ct);
    void Agregar(Proveedor proveedor);
}

public interface ICompraRepository
{
    Task<Compra?> ObtenerAsync(int id, CancellationToken ct);
    Task<PaginaResult<Compra>> BuscarAsync(FiltroCompras filtro, CancellationToken ct);
    void Agregar(Compra compra);
}

public interface IReporteRepository
{
    Task<ResumenVentas> VentasAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct);
    Task<IReadOnlyList<LibroMasVendido>> TopLibrosAsync(int n, CancellationToken ct);
    Task<IReadOnlyList<ClienteFrecuente>> ClientesFrecuentesAsync(int n, CancellationToken ct);
}

public interface IUnitOfWork
{
    /// <summary>Persiste todos los cambios pendientes en una única transacción.</summary>
    Task GuardarCambiosAsync(CancellationToken ct);
}

public interface IPasswordService
{
    string Hash(Usuario usuario, string password);
    bool Verificar(Usuario usuario, string password);
}

public interface ITokenService
{
    AccessToken Crear(Usuario usuario);
}

public interface IAjusteInventarioRepository
{
    Task<PaginaResult<AjusteInventario>> BuscarAsync(FiltroAjustes filtro, CancellationToken ct);
    void Agregar(AjusteInventario ajuste);
}
