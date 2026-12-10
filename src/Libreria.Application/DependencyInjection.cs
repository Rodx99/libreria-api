using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Libreria.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddValidatorsFromAssemblyContaining<LoginValidator>()
        .AddScoped<LibroService>()
        .AddScoped<VentaService>()
        .AddScoped<CatalogoService>()
        .AddScoped<AuthService>()
        .AddScoped<UsuarioService>()
        .AddScoped<CompraService>()
            .AddScoped<InventarioService>()
        .AddScoped<ReporteService>()
        .AddSingleton(TimeProvider.System);
}
