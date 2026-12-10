namespace Libreria.Domain;

/// <summary>Solo se guarda el hash: quien lea la base no puede usar las sesiones.</summary>
public sealed class RefreshToken
{
    private RefreshToken() { }

    public RefreshToken(int usuarioId, string hash, DateTime expiraUtc)
    {
        UsuarioId = usuarioId;
        Hash = hash;
        ExpiraUtc = expiraUtc;
    }

    public int Id { get; private set; }
    public int UsuarioId { get; private set; }
    public string Hash { get; private set; } = "";
    public DateTime ExpiraUtc { get; private set; }
    public DateTime? RevocadoUtc { get; private set; }

    /// <summary>True si se cambió por otro token al refrescar; reutilizarlo delata una copia.</summary>
    public bool Rotado { get; private set; }

    public bool EstaActivo(DateTime ahoraUtc) => RevocadoUtc is null && ahoraUtc < ExpiraUtc;

    public void Revocar(DateTime ahoraUtc) => RevocadoUtc ??= ahoraUtc;

    public void Rotar(DateTime ahoraUtc)
    {
        Revocar(ahoraUtc);
        Rotado = true;
    }
}
