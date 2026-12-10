using Libreria.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Libreria.Infrastructure;

public static class DbSeeder
{
    private const int LargoMinimoPassword = 12;

    /// <summary>Aplica migraciones y, si la base está vacía, crea usuarios y datos de ejemplo.</summary>
    public static async Task InicializarAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LibreriaDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

        await db.Database.MigrateAsync(ct);

        if (!await db.Usuarios.AnyAsync(ct))
        {
            db.Usuarios.AddRange(
                CrearUsuario("admin@libreria.local", "Administración", Roles.Admin, "Seed:AdminPassword"),
                CrearUsuario("vendedor@libreria.local", "Mostrador", Roles.Vendedor, "Seed:VendedorPassword"));
            await db.SaveChangesAsync(ct);
        }

        if (config.GetValue<bool>("Seed:Demo") && !await db.Libros.AnyAsync(ct))
            await SembrarCatalogoAsync(db, ct);

        Usuario CrearUsuario(string correo, string nombre, string rol, string clave)
        {
            var password = config[clave];
            if (password is null || password.Length < LargoMinimoPassword)
                throw new InvalidOperationException(
                    $"Define '{clave}' con al menos {LargoMinimoPassword} caracteres.");

            var usuario = new Usuario(correo, nombre, rol);
            usuario.EstablecerPasswordHash(hasher.HashPassword(usuario, password));
            return usuario;
        }
    }

    private static async Task SembrarCatalogoAsync(LibreriaDbContext db, CancellationToken ct)
    {
        var novela = new Categoria("Novela", "Narrativa");
        var teologia = new Categoria("Teología", "Estudios bíblicos y teológicos");
        var infantil = new Categoria("Infantil", null);
        var lewis = new Autor("C. S. Lewis", null);
        var saintExupery = new Autor("Antoine de Saint-Exupéry", null);
        var arguedas = new Autor("Alcides Arguedas", null);
        db.AddRange(novela, teologia, infantil, lewis, saintExupery, arguedas);
        await db.SaveChangesAsync(ct);

        db.Libros.AddRange(
            new Libro("9780000000011", "Mero cristianismo", "Rayo", 90m, 12, 3, teologia.Id, lewis.Id),
            new Libro("9780000000028", "El principito", "Salamandra", 55m, 20, 5, infantil.Id, saintExupery.Id),
            new Libro("9780000000035", "Raza de bronce", "Juventud", 70m, 2, 4, novela.Id, arguedas.Id));
        db.Clientes.Add(new Cliente("Cliente de ejemplo", "cliente@example.com", null));
        await db.SaveChangesAsync(ct);
    }
}
