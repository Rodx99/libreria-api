using System.Net;
using System.Net.Http.Json;
using Libreria.Application;
using Libreria.Domain;
using Microsoft.AspNetCore.Hosting;

namespace Libreria.IntegrationTests;

public class ApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static async Task<T> LeerAsync<T>(HttpResponseMessage r)
    {
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {await r.Content.ReadAsStringAsync()}");
        return (await r.Content.ReadFromJsonAsync<T>(ApiFactory.Json))!;
    }

    private static async Task<LibroResponse> CrearLibroAsync(HttpClient admin, int stock, decimal precio = 40m,
        string? titulo = null)
    {
        var isbn = Random.Shared.NextInt64(1_000_000_000_000, 9_999_999_999_999).ToString();
        var r = await admin.PostAsJsonAsync("/api/libros",
            new CrearLibroRequest(isbn, titulo ?? $"Libro {isbn}", "Editorial", precio, stock, 1, 1, 1));
        return await LeerAsync<LibroResponse>(r);
    }

    private static Task<HttpResponseMessage> VenderAsync(HttpClient cliente, int libroId, int cantidad,
        int? clienteId = null) =>
        cliente.PostAsJsonAsync("/api/ventas",
            new RegistrarVentaRequest(clienteId, MetodoPago.Efectivo, [new(libroId, cantidad)]), ApiFactory.Json);

    [Fact]
    public async Task Sin_token_responde_401()
    {
        var r = await api.CreateClient().GetAsync("/api/libros");

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Login_con_clave_incorrecta_responde_401()
    {
        var r = await api.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@libreria.local", "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Vendedor_no_puede_crear_libros_ni_ver_reportes()
    {
        var vendedor = await api.ClienteVendedorAsync();

        var crear = await vendedor.PostAsJsonAsync("/api/libros",
            new CrearLibroRequest("9781111111111", "X", "Y", 10, 1, 1, 1, 1));
        var reporte = await vendedor.GetAsync("/api/reportes/top-libros");

        Assert.Equal(HttpStatusCode.Forbidden, crear.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, reporte.StatusCode);
    }

    [Fact]
    public async Task Crud_de_libros_con_baja_logica()
    {
        var admin = await api.ClienteAdminAsync();
        var libro = await CrearLibroAsync(admin, stock: 5, titulo: "Título único 100%_");

        var busqueda = await LeerAsync<PaginaResult<LibroResponse>>(
            await admin.GetAsync($"/api/libros?q={Uri.EscapeDataString("único 100%_")}"));
        Assert.Equal(libro.Id, Assert.Single(busqueda.Items).Id);

        var actualizado = await LeerAsync<LibroResponse>(await admin.PutAsJsonAsync($"/api/libros/{libro.Id}",
            new ActualizarLibroRequest(libro.Isbn, "Nuevo título", "Editorial", 45, 1, 1, 1)));
        Assert.Equal("Nuevo título", actualizado.Titulo);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/libros/{libro.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/libros/{libro.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await VenderAsync(admin, libro.Id, 1)).StatusCode);
    }

    [Fact]
    public async Task Editar_un_libro_no_cambia_el_stock()
    {
        var admin = await api.ClienteAdminAsync();
        var libro = await CrearLibroAsync(admin, stock: 5);
        var json = $$"""
            {"isbn":"{{libro.Isbn}}","titulo":"Otro","editorial":"E","precio":30,"stock":999,
             "stockMinimo":2,"categoriaId":1,"autorId":1}
            """;

        var actualizado = await LeerAsync<LibroResponse>(await admin.PutAsync($"/api/libros/{libro.Id}",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json")));

        Assert.Equal(5, actualizado.Stock);
        Assert.Equal(2, actualizado.StockMinimo);
    }

    [Fact]
    public async Task Datos_invalidos_responden_400_e_isbn_repetido_409()
    {
        var admin = await api.ClienteAdminAsync();
        var libro = await CrearLibroAsync(admin, stock: 1);

        var invalido = await admin.PostAsJsonAsync("/api/libros",
            new CrearLibroRequest("abc", "", "E", -1, -1, 0, 1, 1));
        var repetido = await admin.PostAsJsonAsync("/api/libros",
            new CrearLibroRequest(libro.Isbn, "Otro", "E", 10, 1, 0, 1, 1));
        var lineaNula = await admin.PostAsync("/api/ventas", new StringContent(
            """{"metodoPago":"Efectivo","lineas":[null]}""", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, lineaNula.StatusCode);
    }

    [Fact]
    public async Task Venta_descuenta_stock_y_aparece_en_alertas()
    {
        var vendedor = await api.ClienteVendedorAsync();
        var libro = await CrearLibroAsync(await api.ClienteAdminAsync(), stock: 3, precio: 25.50m);

        var venta = await LeerAsync<VentaResponse>(await VenderAsync(vendedor, libro.Id, 2, clienteId: 1));
        var guardada = await LeerAsync<VentaResponse>(await vendedor.GetAsync($"/api/ventas/{venta.Id}"));
        var despues = await LeerAsync<LibroResponse>(await vendedor.GetAsync($"/api/libros/{libro.Id}"));
        var alertas = await LeerAsync<List<LibroResponse>>(await vendedor.GetAsync("/api/inventario/alertas"));

        Assert.Equal(51m, guardada.Total);
        Assert.Equal("Cliente de ejemplo", guardada.Cliente);
        Assert.Equal(1, despues.Stock);
        Assert.Contains(alertas, a => a.Id == libro.Id);
    }

    [Fact]
    public async Task Venta_sin_stock_responde_422_y_no_descuenta_ninguna_linea()
    {
        var admin = await api.ClienteAdminAsync();
        var conStock = await CrearLibroAsync(admin, stock: 5);
        var agotado = await CrearLibroAsync(admin, stock: 0);

        var r = await admin.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(null, MetodoPago.Qr,
            [new(conStock.Id, 1), new(agotado.Id, 1)]), ApiFactory.Json);
        var despues = await LeerAsync<LibroResponse>(await admin.GetAsync($"/api/libros/{conStock.Id}"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        Assert.Equal(5, despues.Stock);
    }

    [Fact]
    public async Task Ventas_simultaneas_no_venden_dos_veces_el_ultimo_ejemplar()
    {
        var admin = await api.ClienteAdminAsync();

        for (var intento = 0; intento < 5; intento++)
        {
            var libro = await CrearLibroAsync(admin, stock: 1);

            var respuestas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => VenderAsync(admin, libro.Id, 1)));
            var despues = await LeerAsync<LibroResponse>(await admin.GetAsync($"/api/libros/{libro.Id}"));

            Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
            Assert.All(respuestas.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Contains(
                r.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity }));
            Assert.Equal(0, despues.Stock);
        }
    }

    [Fact]
    public async Task Reportes_suman_las_ventas_del_periodo()
    {
        var admin = await api.ClienteAdminAsync();
        var libro = await CrearLibroAsync(admin, stock: 1000, precio: 10m);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow + ReporteService.DesfaseBolivia);
        var url = $"/api/reportes/ventas?desde={hoy:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}";
        var antes = await LeerAsync<ReporteVentas>(await admin.GetAsync(url));

        await LeerAsync<VentaResponse>(await VenderAsync(admin, libro.Id, 500, clienteId: 1));

        var despues = await LeerAsync<ReporteVentas>(await admin.GetAsync(url));
        var top = await LeerAsync<List<LibroMasVendido>>(await admin.GetAsync("/api/reportes/top-libros?n=1"));
        var frecuentes = await LeerAsync<List<ClienteFrecuente>>(
            await admin.GetAsync("/api/reportes/clientes-frecuentes"));

        Assert.Equal(antes.Total + 5000m, despues.Total);
        Assert.Equal(antes.UnidadesVendidas + 500, despues.UnidadesVendidas);
        Assert.Equal(libro.Id, Assert.Single(top).LibroId);
        Assert.Contains(frecuentes, c => c.ClienteId == 1);
    }

    [Theory]
    [InlineData("/api/reportes/ventas")]
    [InlineData("/api/reportes/ventas?desde=2026-02-01&hasta=2026-01-01")]
    [InlineData("/api/reportes/top-libros?n=0")]
    [InlineData("/api/libros?pageSize=1000")]
    public async Task Parametros_fuera_de_rango_responden_400(string url)
    {
        var admin = await api.ClienteAdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Swagger_publica_el_documento_con_seguridad_bearer()
    {
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("\"Bearer\"", json);
        Assert.Contains("/api/ventas", json);
    }

    [Fact]
    public async Task Demasiados_intentos_de_login_responden_429()
    {
        using var limitada = api.WithWebHostBuilder(b => b.UseSetting("RateLimit:Login", "2"));
        var cliente = limitada.CreateClient();
        var estados = new List<HttpStatusCode>();

        for (var i = 0; i < 3; i++)
            estados.Add((await cliente.PostAsJsonAsync("/api/auth/login",
                new LoginRequest("admin@libreria.local", "incorrecta"))).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, estados[^1]);
    }
}
