using System.Linq.Expressions;
using Domain;
using Infra.Configure.Env;
using MongoDB.Driver;
using SharedDomain.Entity;

namespace Infra.Data.Mongo.RepositoryBase;

public abstract class RepositoryMongoBase<T> : IRepositoryBase<T> where T : IEntityBase
{
    protected readonly IMongoCollection<T> _entityCollection;
    protected readonly IMongoClient _mongoClient;
    protected readonly string _database = MongoDBSettings.DataBaseName;

    public RepositoryMongoBase(IMongoClient mongoClient)
    {
        _entityCollection = mongoClient.GetCollection<T>(_database, this.GetCollectionName());
        _mongoClient = mongoClient;
    }

    public abstract string GetCollectionName();

    public virtual async Task<T> Add(T entity)
    {
        await _entityCollection.InsertOneAsync(entity);
        return entity;
    }

    public virtual async Task Delete(T entity) =>
        await _entityCollection.DeleteOneAsync(ConstruirFiltroComProprietario(entity));

    public virtual async Task<T> GetById(string id) =>
        await _entityCollection.Find(x => x.Id == id).FirstOrDefaultAsync();

    public virtual async Task<T> Update(T entity)
    {
        await _entityCollection.ReplaceOneAsync(ConstruirFiltroComProprietario(entity), entity);
        return entity;
    }

    /// <summary>
    /// Defesa em profundidade multi-tenant: para entidades que implementam IEntidadeDoUsuario,
    /// compõe Id e UsuarioId com expressão tipada em TEntity para respeitar o serializer BSON configurado
    /// (ex.: ObjectId em Transacao/Categoria/CustoFixo/CompraPlanejada e string em MetaFinanceira).
    /// </summary>
    internal static FilterDefinition<T> ConstruirFiltroComProprietario(T entity)
    {
        var filtroId = Builders<T>.Filter.Eq(x => x.Id, entity.Id);

        if (entity is not IEntidadeDoUsuario owned || string.IsNullOrEmpty(owned.UsuarioId))
            return filtroId;

        var parametro = Expression.Parameter(typeof(T), "x");
        var propriedade = Expression.Property(parametro, nameof(IEntidadeDoUsuario.UsuarioId));
        var igualdade = Expression.Equal(propriedade, Expression.Constant(owned.UsuarioId, typeof(string)));
        var expressaoProprietario = Expression.Lambda<Func<T, bool>>(igualdade, parametro);

        return Builders<T>.Filter.And(filtroId, Builders<T>.Filter.Where(expressaoProprietario));
    }

    public virtual async Task<IEnumerable<T>> GetWhere(Expression<Func<T, bool>> filtro)
    {
        return await _entityCollection.Find(filtro).ToListAsync();
    }

    public async Task<List<T>> GetByIds(List<string> ids)
    {
        var filter = Builders<T>.Filter.In(x => x.Id, ids);

        return await _entityCollection.Find(filter).ToListAsync();
    }

    public async Task<List<T>> Add(List<T> entitys)
    {
        await _entityCollection.InsertManyAsync(entitys);
        return entitys;
    }
}
