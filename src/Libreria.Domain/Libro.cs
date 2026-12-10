namespace Libreria.Domain;

public sealed class Libro
{
    private Libro() { }

    public Libro(string isbn, string titulo, string editorial, decimal precio, int stock,
        int stockMinimo, int categoriaId, int autorId)
    {
        if (stock < 0) throw new ReglaNegocioException("El stock no puede ser negativo.");

        Actualizar(isbn, titulo, editorial, precio, stockMinimo, categoriaId, autorId);
        Stock = stock;
        Activo = true;
    }

    public int Id { get; private set; }
    public string Isbn { get; private set; } = "";
    public string Titulo { get; private set; } = "";
    public string Editorial { get; private set; } = "";
    public decimal Precio { get; private set; }
    public int Stock { get; private set; }
    public int StockMinimo { get; private set; }
    public bool Activo { get; private set; }
    public int CategoriaId { get; private set; }
    public Categoria? Categoria { get; private set; }
    public int AutorId { get; private set; }
    public Autor? Autor { get; private set; }

    public bool BajoStock => Stock <= StockMinimo;

    /// <summary>Cambia los datos del libro. El stock solo se mueve con ventas y compras.</summary>
    public void Actualizar(string isbn, string titulo, string editorial, decimal precio,
        int stockMinimo, int categoriaId, int autorId)
    {
        if (precio <= 0) throw new ReglaNegocioException("El precio debe ser mayor que cero.");
        if (stockMinimo < 0) throw new ReglaNegocioException("El stock mínimo no puede ser negativo.");

        Isbn = isbn;
        Titulo = titulo;
        Editorial = editorial;
        Precio = precio;
        StockMinimo = stockMinimo;
        CategoriaId = categoriaId;
        AutorId = autorId;
    }

    public void DescontarStock(int cantidad)
    {
        if (cantidad <= 0) throw new ReglaNegocioException("La cantidad debe ser mayor que cero.");
        if (cantidad > Stock)
            throw new ReglaNegocioException($"Stock insuficiente de '{Titulo}': quedan {Stock}.");

        Stock -= cantidad;
    }

    public void ReponerStock(int cantidad)
    {
        if (cantidad <= 0) throw new ReglaNegocioException("La cantidad debe ser mayor que cero.");
        if (cantidad > int.MaxValue - Stock) throw new ReglaNegocioException("El stock resultante es demasiado grande.");

        Stock += cantidad;
    }

    public void DarDeBaja() => Activo = false;
}
