using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Libreria.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Libreria.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:15-alpine").Build();

    // Secretos desechables: se generan en cada ejecución.
    private readonly string _adminPassword = Guid.NewGuid().ToString("N");
    private readonly string _vendedorPassword = Guid.NewGuid().ToString("N");

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting("Jwt:Key", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:AdminPassword", _adminPassword);
        builder.UseSetting("Seed:VendedorPassword", _vendedorPassword);
        builder.UseSetting("Seed:Demo", "true");
        builder.UseSetting("Swagger:Enabled", "true");
        builder.UseSetting("RateLimit:General", "10000");
        builder.UseSetting("RateLimit:Login", "1000");
    }

    public Task<HttpClient> ClienteAdminAsync() => ClienteConSesionAsync("admin@libreria.local", _adminPassword);

    public Task<HttpClient> ClienteVendedorAsync() =>
        ClienteConSesionAsync("vendedor@libreria.local", _vendedorPassword);

    private async Task<HttpClient> ClienteConSesionAsync(string correo, string password)
    {
        var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(correo, password));
        respuesta.EnsureSuccessStatusCode();
        var token = (await respuesta.Content.ReadFromJsonAsync<TokenResponse>(Json))!.Token;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    public Task InitializeAsync() => _db.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}
