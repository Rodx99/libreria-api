using Libreria.Domain;

namespace Libreria.Application;

public sealed record PaginaResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record FiltroLibros(string? Categoria = null, string? Q = null, int Page = 1, int PageSize = 20);

public sealed record GuardarLibroRequest(string Isbn, string Titulo, string Editorial, decimal Precio,
    int Stock, int StockMinimo, int CategoriaId, int AutorId);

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
public sealed record TokenResponse(string Token, DateTime ExpiraUtc, string Rol);

public sealed record ResumenVentas(int CantidadVentas, int UnidadesVendidas, decimal Total);
public sealed record ReporteVentas(DateOnly Desde, DateOnly Hasta, int CantidadVentas, int UnidadesVendidas,
    decimal Total);
public sealed record LibroMasVendido(int LibroId, string Titulo, int Unidades, decimal Total);
public sealed record ClienteFrecuente(int ClienteId, string Nombre, int Compras, decimal Total);
