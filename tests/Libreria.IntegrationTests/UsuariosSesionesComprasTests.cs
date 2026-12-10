using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Libreria.Application;
using Libreria.Domain;

namespace Libreria.IntegrationTests;

public class UsuariosSesionesComprasTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Password = "clave-de-prueba-123";

    private static async Task<T> LeerAsync<T>(HttpResponseMessage r)
    {
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {await r.Content.ReadAsStringAsync()}");
        return (await r.Content.ReadFromJsonAsync<T>(ApiFactory.Json))!;
    }

    private async Task<(UsuarioResponse Usuario, string Correo)> CrearVendedorAsync()
    {
        var admin = await api.ClienteAdminAsync();
        var correo = $"u{Guid.NewGuid():N}@libreria.local";
        var usuario = await LeerAsync<UsuarioResponse>(await admin.PostAsJsonAsync("/api/usuarios",
            new CrearUsuarioRequest(correo.ToUpperInvariant(), "Nuevo", Roles.Vendedor, Password)));
        return (usuario, correo);
    }

    private Task<HttpResponseMessage> LoginAsync(string correo, string password = Password) =>
        api.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(correo, password));

    private Task<HttpResponseMessage> RefrescarAsync(string refreshToken) =>
        api.CreateClient().PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(refreshToken));

    private HttpClient Con(TokenResponse sesion)
    {
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        return cliente;
    }

    [Fact]
    public async Task Admin_crea_usuarios_que_pueden_iniciar_sesion_y_no_se_exponen_hashes()
    {
        var (usuario, correo) = await CrearVendedorAsync();
        var admin = await api.ClienteAdminAsync();

        var sesion = await LeerAsync<TokenResponse>(await LoginAsync(correo));
        var listado = await admin.GetStringAsync("/api/usuarios");

        Assert.Equal(correo, usuario.Correo);
        Assert.Equal(Roles.Vendedor, sesion.Rol);
        Assert.Contains(correo, listado);
        Assert.DoesNotContain("hash", listado, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Gestion_de_usuarios_valida_datos_y_roles()
    {
        var (_, correo) = await CrearVendedorAsync();
        var admin = await api.ClienteAdminAsync();
        var vendedor = await api.ClienteVendedorAsync();

        var repetido = await admin.PostAsJsonAsync("/api/usuarios",
            new CrearUsuarioRequest(correo, "Otro", Roles.Vendedor, Password));
        var invalido = await admin.PostAsJsonAsync("/api/usuarios",
            new CrearUsuarioRequest("no-es-correo", "", "Jefe", "corta"));
        var prohibido = await vendedor.GetAsync("/api/usuarios");

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, prohibido.StatusCode);
    }

    [Fact]
    public async Task Desactivar_un_usuario_corta_el_acceso_al_instante()
    {
        var (usuario, correo) = await CrearVendedorAsync();
        var sesion = await LeerAsync<TokenResponse>(await LoginAsync(correo));
        var admin = await api.ClienteAdminAsync();
        var url = $"/api/usuarios/{usuario.Id}/estado";

        var abierta = Con(sesion);
        Assert.Equal(HttpStatusCode.OK, (await abierta.GetAsync("/api/libros")).StatusCode);

        var r = await admin.PutAsJsonAsync(url, new CambiarEstadoRequest(false));

        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await abierta.GetAsync("/api/libros")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(correo)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync(sesion.RefreshToken)).StatusCode);

        await admin.PutAsJsonAsync(url, new CambiarEstadoRequest(true));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(correo)).StatusCode);
    }

    [Fact]
    public async Task Un_admin_no_puede_desactivarse_a_si_mismo()
    {
        var admin = await api.ClienteAdminAsync();
        var usuarios = await LeerAsync<List<UsuarioResponse>>(await admin.GetAsync("/api/usuarios"));
        var yo = usuarios.Single(u => u.Correo == "admin@libreria.local");

        var r = await admin.PutAsJsonAsync($"/api/usuarios/{yo.Id}/estado", new CambiarEstadoRequest(false));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
    }

    [Fact]
    public async Task Cambiar_la_password_exige_la_actual_y_cierra_las_sesiones()
    {
        var (_, correo) = await CrearVendedorAsync();
        var sesion = await LeerAsync<TokenResponse>(await LoginAsync(correo));
        const string nueva = "otra-clave-distinta-456";

        var mala = await Con(sesion).PutAsJsonAsync("/api/usuarios/me/password",
            new CambiarPasswordRequest("equivocada", nueva));
        var buena = await Con(sesion).PutAsJsonAsync("/api/usuarios/me/password",
            new CambiarPasswordRequest(Password, nueva));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, mala.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, buena.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync(sesion.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(correo)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(correo, nueva)).StatusCode);
    }

    [Fact]
    public async Task Admin_puede_restablecer_la_password_de_otro()
    {
        var (usuario, correo) = await CrearVendedorAsync();
        var admin = await api.ClienteAdminAsync();
        const string nueva = "restablecida-por-admin-9";

        var r = await admin.PutAsJsonAsync($"/api/usuarios/{usuario.Id}/password",
            new RestablecerPasswordRequest(nueva));

        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(correo, nueva)).StatusCode);
    }

    [Fact]
    public async Task El_refresco_rota_el_token_y_reutilizar_el_viejo_cierra_todo()
    {
        var (_, correo) = await CrearVendedorAsync();
        var primera = await LeerAsync<TokenResponse>(await LoginAsync(correo));

        var segunda = await LeerAsync<TokenResponse>(await RefrescarAsync(primera.RefreshToken));
        Assert.NotEqual(primera.RefreshToken, segunda.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await Con(segunda).GetAsync("/api/libros")).StatusCode);

        // Alguien presenta el token ya usado: se asume robo y caen todas las sesiones.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync(primera.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync(segunda.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Logout_invalida_el_refresh_token()
    {
        var (_, correo) = await CrearVendedorAsync();
        var sesion = await LeerAsync<TokenResponse>(await LoginAsync(correo));

        var r = await api.CreateClient().PostAsJsonAsync("/api/auth/logout", new RefreshRequest(sesion.RefreshToken));

        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync(sesion.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync("inventado")).StatusCode);
    }

    [Fact]
    public async Task Presentar_un_token_cerrado_por_logout_no_cierra_las_otras_sesiones()
    {
        var (_, correo) = await CrearVendedorAsync();
        var telefono = await LeerAsync<TokenResponse>(await LoginAsync(correo));
        var computadora = await LeerAsync<TokenResponse>(await LoginAsync(correo));
        await api.CreateClient().PostAsJsonAsync("/api/auth/logout", new RefreshRequest(telefono.RefreshToken));

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefrescarAsync(telefono.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefrescarAsync(computadora.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Compra_a_proveedor_repone_stock_y_queda_en_el_historial()
    {
        var admin = await api.ClienteAdminAsync();
        var proveedor = await LeerAsync<ProveedorResponse>(await admin.PostAsJsonAsync("/api/proveedores",
            new CrearProveedorRequest($"Proveedor {Guid.NewGuid():N}", null, null)));
        var antes = await LeerAsync<LibroResponse>(await admin.GetAsync("/api/libros/1"));

        var compra = await LeerAsync<CompraResponse>(await admin.PostAsJsonAsync("/api/compras",
            new RegistrarCompraRequest(proveedor.Id, [new(1, 4, 20m), new(1, 1, 30m)])));

        var guardada = await LeerAsync<CompraResponse>(await admin.GetAsync($"/api/compras/{compra.Id}"));
        var historial = await LeerAsync<PaginaResult<CompraResponse>>(
            await admin.GetAsync($"/api/compras?proveedorId={proveedor.Id}"));
        var despues = await LeerAsync<LibroResponse>(await admin.GetAsync("/api/libros/1"));

        Assert.Equal(110m, guardada.Total);
        Assert.Equal(2, guardada.Lineas.Count);
        Assert.Equal(proveedor.Nombre, guardada.Proveedor);
        Assert.Equal(compra.Id, Assert.Single(historial.Items).Id);
        Assert.Equal(antes.Stock + 5, despues.Stock);
    }

    [Fact]
    public async Task Compras_validan_datos_proveedor_libro_y_rol()
    {
        var admin = await api.ClienteAdminAsync();
        var vendedor = await api.ClienteVendedorAsync();
        var proveedor = await LeerAsync<ProveedorResponse>(await admin.PostAsJsonAsync("/api/proveedores",
            new CrearProveedorRequest($"Proveedor {Guid.NewGuid():N}", null, null)));

        async Task<HttpStatusCode> Comprar(HttpClient c, int proveedorId, int libroId, int cantidad) =>
            (await c.PostAsJsonAsync("/api/compras",
                new RegistrarCompraRequest(proveedorId, [new(libroId, cantidad, 10m)]))).StatusCode;

        Assert.Equal(HttpStatusCode.Forbidden, await Comprar(vendedor, proveedor.Id, 1, 1));
        Assert.Equal(HttpStatusCode.NotFound, await Comprar(admin, 9999, 1, 1));
        Assert.Equal(HttpStatusCode.NotFound, await Comprar(admin, proveedor.Id, 9999, 1));
        Assert.Equal(HttpStatusCode.BadRequest, await Comprar(admin, proveedor.Id, 1, 0));
    }

    [Fact]
    public async Task Ajuste_de_inventario_mueve_el_stock_y_queda_en_el_historial()
    {
        var admin = await api.ClienteAdminAsync();
        var antes = await LeerAsync<LibroResponse>(await admin.GetAsync("/api/libros/2"));

        var ajuste = await LeerAsync<AjusteResponse>(await admin.PostAsJsonAsync("/api/inventario/ajustes",
            new RegistrarAjusteRequest(2, -1, MotivoAjuste.Danado, "Tapa rota"), ApiFactory.Json));

        var despues = await LeerAsync<LibroResponse>(await admin.GetAsync("/api/libros/2"));
        var historial = await LeerAsync<PaginaResult<AjusteResponse>>(
            await admin.GetAsync("/api/inventario/ajustes?libroId=2"));

        Assert.Equal(antes.Stock - 1, despues.Stock);
        Assert.Equal(antes.Stock, ajuste.StockAnterior);
        Assert.Equal(despues.Stock, ajuste.StockNuevo);
        Assert.Equal(MotivoAjuste.Danado, ajuste.Motivo);
        Assert.Contains(historial.Items, a => a.Id == ajuste.Id && a.Observacion == "Tapa rota");
    }

    [Fact]
    public async Task Ajustes_validan_datos_reglas_y_rol()
    {
        var admin = await api.ClienteAdminAsync();
        var vendedor = await api.ClienteVendedorAsync();

        async Task<HttpStatusCode> Ajustar(HttpClient c, int libroId, int cantidad, MotivoAjuste motivo,
            string? observacion = null) =>
            (await c.PostAsJsonAsync("/api/inventario/ajustes",
                new RegistrarAjusteRequest(libroId, cantidad, motivo, observacion), ApiFactory.Json)).StatusCode;

        Assert.Equal(HttpStatusCode.Forbidden, await Ajustar(vendedor, 1, -1, MotivoAjuste.Perdida));
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.GetAsync("/api/inventario/ajustes")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, await Ajustar(admin, 1, 0, MotivoAjuste.ConteoFisico));
        Assert.Equal(HttpStatusCode.BadRequest, await Ajustar(admin, 1, -1, MotivoAjuste.Otro));
        Assert.Equal(HttpStatusCode.NotFound, await Ajustar(admin, 9999, -1, MotivoAjuste.Perdida));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, await Ajustar(admin, 1, 2, MotivoAjuste.Perdida));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, await Ajustar(admin, 1, -100_00, MotivoAjuste.Perdida));
    }
}
