using Domain.Login.Entity;
using Infra.Configure.Env;
using Infra.Data.Mongo.Config.Interface;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Infra.Data.Mongo.Mappings;

public class RefreshTokenMapping : IMongoMapping
{
    private static ILogger _logger = NullLogger.Instance;

    internal static void ConfigureLogger(ILogger logger)
    {
        _logger = logger;
    }

    public void RegisterMap(IMongoClient mongoClient)
    {
        BsonClassMap.TryRegisterClassMap<RefreshToken>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
            cm.UnmapMember(x => x.TokenEmClaro);
            cm.MapMember(x => x.Token).SetIsRequired(true);
            cm.MapMember(x => x.UsuarioId).SetIsRequired(true);
            cm.MapMember(x => x.DataCriacao).SetSerializer(new DateTimeSerializer(DateTimeKind.Utc, BsonType.DateTime));
            cm.MapMember(x => x.DataExpiracao).SetSerializer(new DateTimeSerializer(DateTimeKind.Utc, BsonType.DateTime));
        });

        var mongoDatabase = mongoClient.GetDatabase(MongoDBSettings.DataBaseName);
        IMongoCollection<RefreshToken> mongoCollection = mongoDatabase.GetCollection<RefreshToken>(nameof(RefreshToken));
        CriarIndex(mongoCollection);
    }

    private static void CriarIndex(IMongoCollection<RefreshToken> mongoCollection)
    {
        var indexDefinicaoToken = Builders<RefreshToken>.IndexKeys
            .Ascending(x => x.Token);

        var indexDefinicaoUsuarioId = Builders<RefreshToken>.IndexKeys
            .Ascending(x => x.UsuarioId);

        var createIndexOptions = new CreateIndexOptions { Background = true };

        mongoCollection.Indexes.CreateOne(new CreateIndexModel<RefreshToken>(indexDefinicaoToken, createIndexOptions));
        mongoCollection.Indexes.CreateOne(new CreateIndexModel<RefreshToken>(indexDefinicaoUsuarioId, createIndexOptions));

        try
        {
            mongoCollection.Indexes.CreateOne(new CreateIndexModel<RefreshToken>(
                Builders<RefreshToken>.IndexKeys.Ascending(x => x.DataExpiracao),
                new CreateIndexOptions
                {
                    Background = true,
                    Name = "ix_refreshtoken_ttl",
                    ExpireAfter = TimeSpan.Zero
                }));
        }
        catch (MongoCommandException ex) when (ex.Code is 85 or 86)
        {
            _logger.LogWarning(
                ex,
                "Conflito ao criar índice TTL em {CollectionName}; índice pré-existente mantido.",
                mongoCollection.CollectionNamespace.CollectionName);
        }
    }
}
