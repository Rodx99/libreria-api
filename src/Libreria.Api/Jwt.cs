using System.Security.Claims;
using System.Text;
using Libreria.Application;
using Libreria.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Libreria.Api;

public sealed class JwtOptions
{
    public const int LargoMinimoClave = 32;

    public string Key { get; init; } = "";
    public string Issuer { get; init; } = "libreria-api";
    public string Audience { get; init; } = "libreria-clientes";
    /// <summary>Corta a propósito: el refresh token renueva la sesión sin volver a pedir la contraseña.</summary>
    public int MinutosDeVida { get; init; } = 15;

    public SymmetricSecurityKey ClaveSimetrica() => new(Encoding.UTF8.GetBytes(Key));
}

internal sealed class TokenService(IOptions<JwtOptions> opciones, TimeProvider reloj) : ITokenService
{
    public AccessToken Crear(Usuario usuario)
    {
        var jwt = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(jwt.MinutosDeVida);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", usuario.Id.ToString()),
                new Claim("email", usuario.Correo),
                new Claim("role", usuario.Rol)
            ]),
            SigningCredentials = new SigningCredentials(jwt.ClaveSimetrica(), SecurityAlgorithms.HmacSha256)
        });

        return new(token, expira);
    }
}
