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
    bool Verificar(Usuario usuario, string password);
}

public interface ITokenService
{
    TokenResponse Crear(Usuario usuario);
}
