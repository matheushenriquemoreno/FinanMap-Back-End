using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace SharedDomain.Security;

/// <summary>
/// Utilitários criptográficos centralizados para geração de OTP, tokens opacos, hashing e comparação segura.
/// </summary>
public static class TokenSecurityHelper
{
    private const string AlfabetoOtp = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public static string GerarCodigoOtp(int tamanho = 6)
    {
        if (tamanho <= 0)
            throw new ArgumentOutOfRangeException(nameof(tamanho), "O tamanho do código OTP deve ser positivo.");

        return RandomNumberGenerator.GetString(AlfabetoOtp, tamanho);
    }

    public static string GerarTokenOpaco(int tamanhoBytes = 32)
    {
        if (tamanhoBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(tamanhoBytes), "O tamanho em bytes do token deve ser positivo.");

        var bytes = RandomNumberGenerator.GetBytes(tamanhoBytes);
        return Base64Url.EncodeToString(bytes);
    }

    public static string ComputarHashSha256(string valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(valor));
        return Convert.ToHexStringLower(hash);
    }

    public static bool CompararTempoConstante(string a, string b)
    {
        if (a is null || b is null)
            return false;

        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }
}
