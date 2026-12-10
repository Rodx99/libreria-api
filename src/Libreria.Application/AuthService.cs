using FluentValidation;

namespace Libreria.Application;

public sealed class AuthService(
    IUsuarioRepository usuarios,
    IPasswordService passwords,
    ITokenService tokens,
    IValidator<LoginRequest> validador)
{
    public async Task<TokenResponse> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        await validador.ValidateAndThrowAsync(r, ct);
        var usuario = await usuarios.ObtenerPorCorreoAsync(r.Correo.Trim().ToLowerInvariant(), ct);

        // Mismo error para correo inexistente y contraseña mala: no revela qué cuentas existen.
        if (usuario is null || !passwords.Verificar(usuario, r.Password))
            throw new CredencialesInvalidasException();

        return tokens.Crear(usuario);
    }
}
