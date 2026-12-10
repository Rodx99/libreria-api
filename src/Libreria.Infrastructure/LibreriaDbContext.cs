using Libreria.Application;
using Libreria.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Libreria.Infrastructure;

public sealed class LibreriaDbContext(DbContextOptions<LibreriaDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Libro> Libros => Set<Libro>();
    public DbSet<Autor> Autores => Set<Autor>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<AjusteInventario> AjustesInventario => Set<AjusteInventario>();

    public async Task GuardarCambiosAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoException("Otra operación modificó los datos al mismo tiempo. Vuelve a intentarlo.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
                                          { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoException("Ya existe un registro con esos datos.");
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Autor>().Property(x => x.Nombre).HasMaxLength(150);
        b.Entity<Autor>().Property(x => x.Biografia).HasMaxLength(2000);

        b.Entity<Categoria>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(80);
            e.Property(x => x.Descripcion).HasMaxLength(500);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        b.Entity<Cliente>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(150);
            e.Property(x => x.Correo).HasMaxLength(200);
            e.Property(x => x.Telefono).HasMaxLength(30);
        });

        b.Entity<Usuario>(e =>
        {
            e.Property(x => x.Correo).HasMaxLength(200);
            e.Property(x => x.Nombre).HasMaxLength(150);
            e.Property(x => x.Rol).HasMaxLength(20);
            e.HasIndex(x => x.Correo).IsUnique();
        });

        b.Entity<RefreshToken>(e =>
        {
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.Hash).IsUnique();
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            // Dos refrescos simultáneos del mismo token: solo uno puede rotarlo.
            e.Property<uint>("Version").IsRowVersion();
        });

        b.Entity<Proveedor>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(150);
            e.Property(x => x.Correo).HasMaxLength(200);
            e.Property(x => x.Telefono).HasMaxLength(30);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        b.Entity<Compra>(e =>
        {
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.HasIndex(x => x.Fecha);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Proveedor).WithMany().HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne().HasForeignKey(x => x.CompraId);
        });

        b.Entity<AjusteInventario>(e =>
        {
            e.ToTable("AjustesInventario", t => t.HasCheckConstraint("CK_AjustesInventario_Cantidad", "\"Cantidad\" <> 0"));
            e.Property(x => x.Motivo).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Observacion).HasMaxLength(300);
            e.HasIndex(x => new { x.LibroId, x.Fecha });
            e.HasOne(x => x.Libro).WithMany().HasForeignKey(x => x.LibroId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<DetalleCompra>(e =>
        {
            e.ToTable("DetallesCompra");
            e.Property(x => x.CostoUnitario).HasPrecision(10, 2);
            e.Ignore(x => x.Subtotal);
            e.HasOne(x => x.Libro).WithMany().HasForeignKey(x => x.LibroId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Libro>(e =>
        {
            e.Property(x => x.Isbn).HasMaxLength(13);
            e.Property(x => x.Titulo).HasMaxLength(200);
            e.Property(x => x.Editorial).HasMaxLength(120);
            e.Property(x => x.Precio).HasPrecision(10, 2);
            e.Ignore(x => x.BajoStock);
            e.HasIndex(x => x.Isbn).IsUnique();
            e.HasOne(x => x.Categoria).WithMany().HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Autor).WithMany().HasForeignKey(x => x.AutorId).OnDelete(DeleteBehavior.Restrict);
            // Concurrencia optimista sobre la columna de sistema xmin: evita vender dos veces el último ejemplar.
            e.Property<uint>("Version").IsRowVersion();
            e.ToTable(t => t.HasCheckConstraint("CK_Libros_Stock", "\"Stock\" >= 0"));
        });

        b.Entity<Venta>(e =>
        {
            e.Property(x => x.Total).HasPrecision(12, 2);
            e.Property(x => x.MetodoPago).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Fecha);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne().HasForeignKey(x => x.VentaId);
        });

        b.Entity<DetalleVenta>(e =>
        {
            e.Property(x => x.PrecioUnitario).HasPrecision(10, 2);
            e.Ignore(x => x.Subtotal);
            e.HasOne(x => x.Libro).WithMany().HasForeignKey(x => x.LibroId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

/// <summary>Solo para 'dotnet ef'; la cadena real llega por configuración.</summary>
internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<LibreriaDbContext>
{
    public LibreriaDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LibreriaDbContext>().UseNpgsql("Host=localhost;Database=libreria").Options);
}
