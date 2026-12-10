namespace Libreria.Domain;

public sealed class Proveedor
{
    private Proveedor() { }

    public Proveedor(string nombre, string? correo, string? telefono)
    {
        Nombre = nombre;
        Correo = correo;
        Telefono = telefono;
    }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = "";
    public string? Correo { get; private set; }
    public string? Telefono { get; private set; }
}

public sealed class DetalleCompra
{
    private DetalleCompra() { }

    internal DetalleCompra(Libro libro, int cantidad, decimal costoUnitario)
    {
        LibroId = libro.Id;
        Libro = libro;
        Cantidad = cantidad;
        CostoUnitario = costoUnitario;
    }

    public int Id { get; private set; }
    public int CompraId { get; private set; }
    public int LibroId { get; private set; }
    public Libro? Libro { get; private set; }
    public int Cantidad { get; private set; }
    public decimal CostoUnitario { get; private set; }

    public decimal Subtotal => CostoUnitario * Cantidad;
}

public sealed class Compra
{
    private readonly List<DetalleCompra> _detalles = [];

    private Compra() { }

    public int Id { get; private set; }
    public DateTime Fecha { get; private set; }
    public int ProveedorId { get; private set; }
    public Proveedor? Proveedor { get; private set; }
    public int UsuarioId { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyCollection<DetalleCompra> Detalles => _detalles;

    public static Compra Registrar(int proveedorId, int usuarioId,
        IReadOnlyCollection<(Libro Libro, int Cantidad, decimal CostoUnitario)> lineas, DateTime fechaUtc)
    {
        if (lineas.Count == 0) throw new ReglaNegocioException("La compra necesita al menos un libro.");

        var compra = new Compra { ProveedorId = proveedorId, UsuarioId = usuarioId, Fecha = fechaUtc };

        foreach (var (libro, cantidad, costo) in lineas)
        {
            if (!libro.Activo) throw new ReglaNegocioException($"'{libro.Titulo}' está dado de baja.");
            if (costo <= 0) throw new ReglaNegocioException("El costo debe ser mayor que cero.");
            libro.ReponerStock(cantidad);
            compra._detalles.Add(new DetalleCompra(libro, cantidad, costo));
        }

        compra.Total = compra._detalles.Sum(d => d.Subtotal);
        return compra;
    }
}
