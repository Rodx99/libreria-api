using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Libreria.Domain;

namespace Libreria.Application;

public sealed class AuthService(
    IUsuarioRepository usuarios,
    IRefreshTokenRepository refreshTokens,
    IPasswordService passwords,
    ITokenService tokens,
    IUnitOfWork uow,
    IValidator<LoginRequest> validador,
    IValidator<RefreshRequest> validadorRefresh,
    TimeProvider reloj)
{
    public static readonly TimeSpan VidaRefresh = TimeSpan.FromDays(7);
    private const int BytesDelToken = 32;

    public async Task<TokenResponse> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        await validador.ValidateAndThrowAsync(r, ct);
        var usuario = await usuarios.ObtenerPorCorreoAsync(r.Correo.Trim().ToLowerInvariant(), ct);

        // Mismo error para correo inexistente, cuenta desactivada y contraseña mala.
        if (usuario is null || !passwords.Verificar(usuario, r.Password) || !usuario.Activo)
            throw new CredencialesInvalidasException();

        await refreshTokens.EliminarExpiradosAsync(usuario.Id, Ahora(), ct);
        return await AbrirSesionAsync(usuario, ct);
    }

    public async Task<TokenResponse> RefrescarAsync(RefreshRequest r, CancellationToken ct)
    {
        await validadorRefresh.ValidateAndThrowAsync(r, ct);
        var token = await refreshTokens.ObtenerPorHashAsync(Hash(r.RefreshToken), ct)
            ?? throw new SesionInvalidaException();

        if (token.Rotado)
        {
            // Reutilizar un token ya rotado indica que alguien lo copió: se cierran todas las sesiones.
            await RevocarTodoAsync(token.UsuarioId, ct);
            await uow.GuardarCambiosAsync(ct);
            throw new SesionInvalidaException();
        }

        var usuario = await usuarios.ObtenerAsync(token.UsuarioId, ct);
        if (!token.EstaActivo(Ahora()) || usuario is not { Activo: true })
            throw new SesionInvalidaException();

        token.Rotar(Ahora());
        return await AbrirSesionAsync(usuario, ct);
    }

    public async Task LogoutAsync(RefreshRequest r, CancellationToken ct)
    {
        await validadorRefresh.ValidateAndThrowAsync(r, ct);
        var token = await refreshTokens.ObtenerPorHashAsync(Hash(r.RefreshToken), ct);

        token?.Revocar(Ahora());
        await uow.GuardarCambiosAsync(ct);
    }

    /// <summary>Marca como revocadas las sesiones del usuario; el llamador guarda los cambios.</summary>
    internal async Task RevocarTodoAsync(int usuarioId, CancellationToken ct)
    {
        foreach (var token in await refreshTokens.SinRevocarAsync(usuarioId, ct))
            token.Revocar(Ahora());
    }

    private async Task<TokenResponse> AbrirSesionAsync(Usuario usuario, CancellationToken ct)
    {
        var refresh = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(BytesDelToken));
        var expira = Ahora() + VidaRefresh;
        refreshTokens.Agregar(new RefreshToken(usuario.Id, Hash(refresh), expira));
        await uow.GuardarCambiosAsync(ct);

        var acceso = tokens.Crear(usuario);
        return new(acceso.Token, acceso.ExpiraUtc, usuario.Rol, refresh, expira);
    }

    private DateTime Ahora() => reloj.GetUtcNow().UtcDateTime;

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
