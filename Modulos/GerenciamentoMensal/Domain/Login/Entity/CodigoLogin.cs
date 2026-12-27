using Domain.Entity;
using SharedDomain.Security;
using SharedDomain.Validator;

namespace Domain.Login.Entity
{
    public class CodigoLogin : EntityBase
    {
        public const int MaxTentativasFalhas = 5;

        public string Codigo { get; set; }
        public string CodigoHash { get; private set; }
        public int TentativasFalhas { get; private set; }
        public string Email { get; set; }
        public DateTime DataCriacao { get; protected set; }
        public DateTime DataExpiracao { get; protected set; }
        public int MinutosExpiracao { get; private set; } = 15;

        private CodigoLogin(string email)
        {
            var emailNormalizado = email?.Trim().ToLowerInvariant() ?? string.Empty;

            if (EmailValidator.IsValidEmail(emailNormalizado))
            {
                Codigo = TokenSecurityHelper.GerarCodigoOtp();
                CodigoHash = TokenSecurityHelper.ComputarHashSha256(Codigo);
            }

            TentativasFalhas = 0;
            DataCriacao = DateTime.UtcNow;
            DataExpiracao = DataCriacao.AddMinutes(MinutosExpiracao);
            Email = emailNormalizado;
        }

        public static CodigoLogin Create(string email) => new(email);

        /// <summary>
        /// Valida se o codigo informado e valido para o email utilizando hash SHA-256 e comparação em tempo constante.
        /// </summary>
        /// <param name="email">Email do usuario</param>
        /// <param name="codigo">Codigo enviado no e-mail</param>
        /// <returns>true caso o codigo e o email estejam validos, e false caso o contrario</returns>
        public bool CodigoValido(string email, string codigo)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(codigo) || string.IsNullOrEmpty(CodigoHash))
                return false;

            if (TentativasFalhas >= MaxTentativasFalhas)
                return false;

            var emailNormalizado = email.Trim().ToLowerInvariant();
            var codigoNormalizado = codigo.Trim().ToUpperInvariant();
            var hashInformado = TokenSecurityHelper.ComputarHashSha256(codigoNormalizado);

            return string.Equals(this.Email, emailNormalizado, StringComparison.Ordinal)
                && TokenSecurityHelper.CompararTempoConstante(this.CodigoHash, hashInformado);
        }

        public bool EstaExpirado()
        {
            return DateTime.UtcNow > DataExpiracao;
        }
    }
}
