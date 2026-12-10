using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Libreria.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services
        .AddDbContext<LibreriaDbContext>((sp, o) => o.UseNpgsql(
            sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:Default.")))
        .AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LibreriaDbContext>())
        .AddScoped<ILibroRepository, LibroRepository>()
        .AddScoped<IVentaRepository, VentaRepository>()
        .AddScoped<IClienteRepository, ClienteRepository>()
        .AddScoped<ICatalogoRepository, CatalogoRepository>()
        .AddScoped<IUsuarioRepository, UsuarioRepository>()
        .AddScoped<IReporteRepository, ReporteRepository>()
        .AddScoped<IRefreshTokenRepository, RefreshTokenRepository>()
        .AddScoped<IProveedorRepository, ProveedorRepository>()
        .AddScoped<ICompraRepository, CompraRepository>()
            .AddScoped<IAjusteInventarioRepository, AjusteInventarioRepository>()
        .AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>()
        .AddSingleton<IPasswordService, PasswordService>();
}
