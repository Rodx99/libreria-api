namespace Libreria.Domain;

public enum MetodoPago { Efectivo, Qr, Tarjeta }

public sealed class DetalleVenta
{
    private DetalleVenta() { }

    internal DetalleVenta(Libro libro, int cantidad)
    {
        LibroId = libro.Id;
        Libro = libro;
        Cantidad = cantidad;
        PrecioUnitario = libro.Precio;
    }

    public int Id { get; private set; }
    public int VentaId { get; private set; }
    public int LibroId { get; private set; }
    public Libro? Libro { get; private set; }
    public int Cantidad { get; private set; }

    /// <summary>Precio al momento de la venta: no cambia si luego sube el libro.</summary>
    public decimal PrecioUnitario { get; private set; }

    public decimal Subtotal => PrecioUnitario * Cantidad;
}

public sealed class Venta
{
    private readonly List<DetalleVenta> _detalles = [];

    private Venta() { }

    public int Id { get; private set; }
    public DateTime Fecha { get; private set; }
    public int UsuarioId { get; private set; }
    public int? ClienteId { get; private set; }
    public Cliente? Cliente { get; private set; }
    public MetodoPago MetodoPago { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyCollection<DetalleVenta> Detalles => _detalles;

    public static Venta Registrar(int usuarioId, int? clienteId, MetodoPago metodoPago,
        IReadOnlyCollection<(Libro Libro, int Cantidad)> lineas, DateTime fechaUtc)
    {
        if (lineas.Count == 0) throw new ReglaNegocioException("La venta necesita al menos un libro.");

        var venta = new Venta
        {
            UsuarioId = usuarioId,
            ClienteId = clienteId,
            MetodoPago = metodoPago,
            Fecha = fechaUtc
        };

        foreach (var (libro, cantidad) in lineas)
        {
            if (!libro.Activo) throw new ReglaNegocioException($"'{libro.Titulo}' está dado de baja.");
            libro.DescontarStock(cantidad);
            venta._detalles.Add(new DetalleVenta(libro, cantidad));
        }

        venta.Total = venta._detalles.Sum(d => d.Subtotal);
        return venta;
    }
}
