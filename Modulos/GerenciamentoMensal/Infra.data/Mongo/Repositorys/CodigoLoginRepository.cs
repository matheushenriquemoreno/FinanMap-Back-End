using Domain.Login.Entity;
using Domain.Login.Repository;
using Infra.Data.Mongo.RepositoryBase;
using MongoDB.Driver;
using SharedDomain.Security;

namespace Infra.Data.Mongo.Repositorys
{
    public class CodigoLoginRepository : RepositoryMongoBase<CodigoLogin>, ICodigoLoginRepository
    {
        public CodigoLoginRepository(IMongoClient mongoClient) : base(mongoClient)
        {
        }

        public override string GetCollectionName()
        {
            return nameof(CodigoLogin);
        }

        public async Task<CodigoLogin> GetByEmail(string Email)
        {
            var emailNormalizado = NormalizarEmail(Email);
            return await _entityCollection
                .Find(x => x.Email == emailNormalizado)
                .FirstOrDefaultAsync();
        }

        public async Task<CodigoLogin> GetByCodigo(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return null;

            var codigoHash = TokenSecurityHelper.ComputarHashSha256(codigo.Trim().ToUpperInvariant());
            return await _entityCollection
                .Find(x => x.CodigoHash == codigoHash)
                .FirstOrDefaultAsync();
        }

        public async Task DeleteExpirados(string email)
        {
            var emailNormalizado = NormalizarEmail(email);
            await _entityCollection.DeleteManyAsync(x => x.Email == emailNormalizado && x.DataExpiracao < DateTime.UtcNow);
        }

        public async Task DeleteExpirados()
        {
            await _entityCollection.DeleteManyAsync(x => x.DataExpiracao < DateTime.UtcNow);
        }

        public async Task DeleteByEmailAsync(string email)
        {
            var emailNormalizado = NormalizarEmail(email);
            await _entityCollection.DeleteManyAsync(x => x.Email == emailNormalizado);
        }

        public async Task<CodigoLogin> ObterMaisRecentePorEmailAsync(string email)
        {
            var emailNormalizado = NormalizarEmail(email);
            return await _entityCollection
                .Find(x => x.Email == emailNormalizado)
                .SortByDescending(x => x.DataCriacao)
                .FirstOrDefaultAsync();
        }

        public async Task<CodigoLogin> ConsumirCodigoValidoAsync(string email, string codigoHash)
        {
            var emailNormalizado = NormalizarEmail(email);
            var agora = DateTime.UtcNow;

            var filter = Builders<CodigoLogin>.Filter.And(
                Builders<CodigoLogin>.Filter.Eq(x => x.Email, emailNormalizado),
                Builders<CodigoLogin>.Filter.Eq(x => x.CodigoHash, codigoHash),
                Builders<CodigoLogin>.Filter.Gt(x => x.DataExpiracao, agora),
                Builders<CodigoLogin>.Filter.Lt(x => x.TentativasFalhas, CodigoLogin.MaxTentativasFalhas));

            return await _entityCollection.FindOneAndDeleteAsync(filter);
        }

        public async Task RegistrarTentativaFalhaAsync(string email)
        {
            var emailNormalizado = NormalizarEmail(email);
            var agora = DateTime.UtcNow;

            var filterAtivos = Builders<CodigoLogin>.Filter.And(
                Builders<CodigoLogin>.Filter.Eq(x => x.Email, emailNormalizado),
                Builders<CodigoLogin>.Filter.Gt(x => x.DataExpiracao, agora));

            var update = Builders<CodigoLogin>.Update.Inc(x => x.TentativasFalhas, 1);
            await _entityCollection.UpdateManyAsync(filterAtivos, update);

            var filterExcedidos = Builders<CodigoLogin>.Filter.And(
                Builders<CodigoLogin>.Filter.Eq(x => x.Email, emailNormalizado),
                Builders<CodigoLogin>.Filter.Gte(x => x.TentativasFalhas, CodigoLogin.MaxTentativasFalhas));

            await _entityCollection.DeleteManyAsync(filterExcedidos);
        }

        private static string NormalizarEmail(string email)
            => email?.Trim().ToLowerInvariant() ?? string.Empty;
    }
}
