namespace Libreria.Domain;

public sealed class Autor
{
    private Autor() { }

    public Autor(string nombre, string? biografia)
    {
        Nombre = nombre;
        Biografia = biografia;
    }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = "";
    public string? Biografia { get; private set; }
}

public sealed class Categoria
{
    private Categoria() { }

    public Categoria(string nombre, string? descripcion)
    {
        Nombre = nombre;
        Descripcion = descripcion;
    }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = "";
    public string? Descripcion { get; private set; }
}

public sealed class Cliente
{
    private Cliente() { }

    public Cliente(string nombre, string? correo, string? telefono)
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
