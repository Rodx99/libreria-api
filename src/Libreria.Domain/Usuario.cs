namespace Libreria.Domain;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Vendedor = "Vendedor";
}

public sealed class Usuario
{
    private Usuario() { }

    public Usuario(string correo, string nombre, string rol)
    {
        Correo = correo;
        Nombre = nombre;
        Rol = rol;
        Activo = true;
    }

    public int Id { get; private set; }
    public string Correo { get; private set; } = "";
    public string Nombre { get; private set; } = "";
    public string Rol { get; private set; } = Roles.Vendedor;
    public string PasswordHash { get; private set; } = "";

    public bool Activo { get; private set; }

    public void Activar() => Activo = true;
    public void Desactivar() => Activo = false;
    public void EstablecerPasswordHash(string hash) => PasswordHash = hash;
}
