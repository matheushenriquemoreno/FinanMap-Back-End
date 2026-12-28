using Domain.Entity;
using SharedDomain.Security;

namespace Domain.Login.Entity;

public class RefreshToken : EntityBase
{
    /// <summary>
    /// Token opaco em texto claro disponível apenas em memória no momento da emissão (não persistido no banco).
    /// </summary>
    public string TokenEmClaro { get; private set; }

    /// <summary>
    /// Hash SHA-256 do token opaco, persistido no MongoDB.
    /// </summary>
    public string Token { get; private set; }

    public string UsuarioId { get; private set; }
    public DateTime DataCriacao { get; private set; }
    public DateTime DataExpiracao { get; private set; }

    private const int DiasExpiracao = 45;

    private RefreshToken(string usuarioId)
    {
        TokenEmClaro = TokenSecurityHelper.GerarTokenOpaco(32);
        Token = TokenSecurityHelper.ComputarHashSha256(TokenEmClaro);
        UsuarioId = usuarioId;
        DataCriacao = DateTime.UtcNow;
        DataExpiracao = DataCriacao.AddDays(DiasExpiracao);
    }

    public static RefreshToken Create(string usuarioId) => new(usuarioId);

    /// <summary>
    /// Identifica tokens emitidos antes do PR de segurança, quando o valor opaco era
    /// persistido em texto claro como GUID no formato "N" (32 caracteres hexadecimais).
    /// </summary>
    public static bool EhTokenLegado(string token)
        => !string.IsNullOrEmpty(token)
           && token.Length == 32
           && Guid.TryParseExact(token, "N", out _);

    public bool EstaExpirado() => DateTime.UtcNow > DataExpiracao;
}
