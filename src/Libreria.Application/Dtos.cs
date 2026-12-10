using Libreria.Domain;

namespace Libreria.Application;

public sealed record PaginaResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record FiltroLibros(string? Categoria = null, string? Q = null, int Page = 1, int PageSize = 20);

/// <summary>Datos comunes de un libro, sin el stock.</summary>
public interface IDatosLibro
{
    string Isbn { get; }
    string Titulo { get; }
    string Editorial { get; }
    decimal Precio { get; }
    int StockMinimo { get; }
    int CategoriaId { get; }
    int AutorId { get; }
}

/// <summary>Alta de un libro con su stock inicial.</summary>
public sealed record CrearLibroRequest(string Isbn, string Titulo, string Editorial, decimal Precio,
    int Stock, int StockMinimo, int CategoriaId, int AutorId) : IDatosLibro;

/// <summary>Edición de un libro. No incluye stock: solo lo mueven las ventas y las compras.</summary>
public sealed record ActualizarLibroRequest(string Isbn, string Titulo, string Editorial, decimal Precio,
    int StockMinimo, int CategoriaId, int AutorId) : IDatosLibro;

public sealed record LibroResponse(int Id, string Isbn, string Titulo, string Editorial, decimal Precio,
    int Stock, int StockMinimo, bool BajoStock, int CategoriaId, string? Categoria, int AutorId, string? Autor)
{
    public static LibroResponse De(Libro l) => new(l.Id, l.Isbn, l.Titulo, l.Editorial, l.Precio, l.Stock,
        l.StockMinimo, l.BajoStock, l.CategoriaId, l.Categoria?.Nombre, l.AutorId, l.Autor?.Nombre);
}

public sealed record LineaVentaRequest(int LibroId, int Cantidad);

public sealed record RegistrarVentaRequest(int? ClienteId, MetodoPago MetodoPago,
    IReadOnlyList<LineaVentaRequest> Lineas);

public sealed record LineaVentaResponse(int LibroId, string? Titulo, int Cantidad, decimal PrecioUnitario,
    decimal Subtotal);

public sealed record VentaResponse(int Id, DateTime Fecha, int? ClienteId, string? Cliente,
    MetodoPago MetodoPago, decimal Total, IReadOnlyList<LineaVentaResponse> Lineas)
{
    public static VentaResponse De(Venta v) => new(v.Id, v.Fecha, v.ClienteId, v.Cliente?.Nombre, v.MetodoPago,
        v.Total, v.Detalles.Select(d => new LineaVentaResponse(d.LibroId, d.Libro?.Titulo, d.Cantidad,
            d.PrecioUnitario, d.Subtotal)).ToList());
}

public sealed record CrearAutorRequest(string Nombre, string? Biografia);
public sealed record CrearCategoriaRequest(string Nombre, string? Descripcion);
public sealed record CrearClienteRequest(string Nombre, string? Correo, string? Telefono);

public sealed record LoginRequest(string Correo, string Password);
public sealed record AccessToken(string Token, DateTime ExpiraUtc);
public sealed record TokenResponse(string Token, DateTime ExpiraUtc, string Rol, string RefreshToken,
    DateTime RefreshExpiraUtc);
public sealed record RefreshRequest(string RefreshToken);

public sealed record CrearUsuarioRequest(string Correo, string Nombre, string Rol, string Password);
public sealed record CambiarEstadoRequest(bool Activo);
public sealed record CambiarPasswordRequest(string PasswordActual, string PasswordNueva);
public sealed record RestablecerPasswordRequest(string PasswordNueva);
public sealed record UsuarioResponse(int Id, string Correo, string Nombre, string Rol, bool Activo)
{
    public static UsuarioResponse De(Usuario u) => new(u.Id, u.Correo, u.Nombre, u.Rol, u.Activo);
}

public sealed record CrearProveedorRequest(string Nombre, string? Correo, string? Telefono);
public sealed record ProveedorResponse(int Id, string Nombre, string? Correo, string? Telefono)
{
    public static ProveedorResponse De(Proveedor p) => new(p.Id, p.Nombre, p.Correo, p.Telefono);
}

public sealed record LineaCompraRequest(int LibroId, int Cantidad, decimal CostoUnitario);
public sealed record RegistrarCompraRequest(int ProveedorId, IReadOnlyList<LineaCompraRequest> Lineas);
public sealed record FiltroCompras(int? ProveedorId = null, int Page = 1, int PageSize = 20);
public sealed record LineaCompraResponse(int LibroId, string? Titulo, int Cantidad, decimal CostoUnitario,
    decimal Subtotal);
public sealed record CompraResponse(int Id, DateTime Fecha, int ProveedorId, string? Proveedor, decimal Total,
    IReadOnlyList<LineaCompraResponse> Lineas)
{
    public static CompraResponse De(Compra c) => new(c.Id, c.Fecha, c.ProveedorId, c.Proveedor?.Nombre, c.Total,
        c.Detalles.Select(d => new LineaCompraResponse(d.LibroId, d.Libro?.Titulo, d.Cantidad, d.CostoUnitario,
            d.Subtotal)).ToList());
}

public sealed record ResumenVentas(int CantidadVentas, int UnidadesVendidas, decimal Total);
public sealed record ReporteVentas(DateOnly Desde, DateOnly Hasta, int CantidadVentas, int UnidadesVendidas,
    decimal Total);
public sealed record LibroMasVendido(int LibroId, string Titulo, int Unidades, decimal Total);
public sealed record ClienteFrecuente(int ClienteId, string Nombre, int Compras, decimal Total);

public sealed record RegistrarAjusteRequest(int LibroId, int Cantidad, MotivoAjuste Motivo, string? Observacion);
public sealed record FiltroAjustes(int? LibroId = null, int Page = 1, int PageSize = 20);
public sealed record AjusteResponse(int Id, DateTime Fecha, int LibroId, string? Titulo, MotivoAjuste Motivo,
    int Cantidad, int StockAnterior, int StockNuevo, string? Observacion, int UsuarioId)
{
    public static AjusteResponse De(AjusteInventario a) => new(a.Id, a.Fecha, a.LibroId, a.Libro?.Titulo, a.Motivo,
        a.Cantidad, a.StockAnterior, a.StockNuevo, a.Observacion, a.UsuarioId);
}
