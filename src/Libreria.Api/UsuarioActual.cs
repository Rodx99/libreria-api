using System.Security.Claims;

namespace Libreria.Api;

internal static class UsuarioActual
{
    public static int Id(this ClaimsPrincipal usuario) => int.Parse(usuario.FindFirst("sub")!.Value);
}
