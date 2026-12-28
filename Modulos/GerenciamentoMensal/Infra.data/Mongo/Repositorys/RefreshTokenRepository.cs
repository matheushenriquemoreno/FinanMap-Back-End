using Domain.Login.Entity;
using Domain.Login.Repository;
using Infra.Data.Mongo.RepositoryBase;
using MongoDB.Driver;

namespace Infra.Data.Mongo.Repositorys;

public class RefreshTokenRepository : RepositoryMongoBase<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(IMongoClient mongoClient) : base(mongoClient)
    {
    }

    public override string GetCollectionName()
    {
        return nameof(RefreshToken);
    }

    public async Task<RefreshToken> GetByToken(string token)
    {
        return await _entityCollection
            .Find(x => x.Token == token)
            .FirstOrDefaultAsync();
    }

    public async Task DeleteByUsuarioId(string usuarioId)
    {
        await _entityCollection.DeleteManyAsync(x => x.UsuarioId == usuarioId);
    }

    public async Task<RefreshToken> ConsumirPorTokenHashAsync(string tokenHash)
    {
        var filter = Builders<RefreshToken>.Filter.And(
            Builders<RefreshToken>.Filter.Eq(x => x.Token, tokenHash),
            Builders<RefreshToken>.Filter.Gt(x => x.DataExpiracao, DateTime.UtcNow));

        return await _entityCollection.FindOneAndDeleteAsync(filter);
    }

    /// <summary>
    /// Consome um refresh token legado persistido em texto claro (emitido antes do hash SHA-256).
    /// Deve ser usado apenas quando o valor recebido tem o formato legado de GUID.
    /// </summary>
    public async Task<RefreshToken> ConsumirLegadoEmTextoClaroAsync(string tokenEmTextoClaro)
    {
        var filter = Builders<RefreshToken>.Filter.And(
            Builders<RefreshToken>.Filter.Eq(x => x.Token, tokenEmTextoClaro),
            Builders<RefreshToken>.Filter.Gt(x => x.DataExpiracao, DateTime.UtcNow));

        return await _entityCollection.FindOneAndDeleteAsync(filter);
    }

    public async Task DeleteByTokenHashAndUsuarioIdAsync(string tokenHash, string usuarioId)
    {
        var filter = Builders<RefreshToken>.Filter.And(
            Builders<RefreshToken>.Filter.Eq(x => x.Token, tokenHash),
            Builders<RefreshToken>.Filter.Eq(x => x.UsuarioId, usuarioId));

        await _entityCollection.DeleteOneAsync(filter);
    }

    public async Task DeleteLegadoEmTextoClaroAsync(string tokenEmTextoClaro, string usuarioId)
    {
        var filter = Builders<RefreshToken>.Filter.And(
            Builders<RefreshToken>.Filter.Eq(x => x.Token, tokenEmTextoClaro),
            Builders<RefreshToken>.Filter.Eq(x => x.UsuarioId, usuarioId));

        await _entityCollection.DeleteOneAsync(filter);
    }
}
