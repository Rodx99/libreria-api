namespace Libreria.Domain;

public sealed class Libro
{
    private Libro() { }

    public Libro(string isbn, string titulo, string editorial, decimal precio, int stock,
        int stockMinimo, int categoriaId, int autorId)
    {
        Actualizar(isbn, titulo, editorial, precio, stock, stockMinimo, categoriaId, autorId);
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

    public void Actualizar(string isbn, string titulo, string editorial, decimal precio, int stock,
        int stockMinimo, int categoriaId, int autorId)
    {
        if (precio <= 0) throw new ReglaNegocioException("El precio debe ser mayor que cero.");
        if (stock < 0 || stockMinimo < 0) throw new ReglaNegocioException("El stock no puede ser negativo.");

        Isbn = isbn;
        Titulo = titulo;
        Editorial = editorial;
        Precio = precio;
        Stock = stock;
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
