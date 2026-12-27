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

public class CodigoLoginMapping : IMongoMapping
{
    private static ILogger _logger = NullLogger.Instance;

    internal static void ConfigureLogger(ILogger logger)
    {
        _logger = logger;
    }

    public void RegisterMap(IMongoClient mongoClient)
    {
        BsonClassMap.TryRegisterClassMap<CodigoLogin>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
            cm.UnmapMember(x => x.Codigo);
            cm.MapMember(x => x.Email).SetIsRequired(true);
            cm.MapMember(x => x.CodigoHash).SetIsRequired(true);
            cm.MapMember(x => x.TentativasFalhas).SetDefaultValue(0);
            cm.MapMember(x => x.DataCriacao).SetSerializer(new DateTimeSerializer(DateTimeKind.Utc, BsonType.DateTime));
            cm.MapMember(x => x.DataExpiracao).SetSerializer(new DateTimeSerializer(DateTimeKind.Utc, BsonType.DateTime));
        });

        var mongoDatabase = mongoClient.GetDatabase(MongoDBSettings.DataBaseName);
        IMongoCollection<CodigoLogin> mongoCollection = mongoDatabase.GetCollection<CodigoLogin>(nameof(CodigoLogin));
        CriarIndex(mongoCollection);
    }

    private static void CriarIndex(IMongoCollection<CodigoLogin> mongoCollection)
    {
        TentarCriarIndice(
            mongoCollection,
            new CreateIndexModel<CodigoLogin>(
                Builders<CodigoLogin>.IndexKeys
                    .Ascending(x => x.Email)
                    .Ascending(x => x.CodigoHash),
                new CreateIndexOptions
                {
                    Background = true,
                    Name = "ix_codigologin_email_hash"
                }));

        TentarCriarIndice(
            mongoCollection,
            new CreateIndexModel<CodigoLogin>(
                Builders<CodigoLogin>.IndexKeys.Ascending(x => x.DataExpiracao),
                new CreateIndexOptions
                {
                    Background = true,
                    Name = "ix_codigologin_ttl",
                    ExpireAfter = TimeSpan.Zero
                }));
    }

    private static void TentarCriarIndice(
        IMongoCollection<CodigoLogin> mongoCollection,
        CreateIndexModel<CodigoLogin> modelo)
    {
        try
        {
            mongoCollection.Indexes.CreateOne(modelo);
        }
        catch (MongoCommandException ex) when (ex.Code is 85 or 86)
        {
            _logger.LogWarning(
                ex,
                "Conflito ao criar índice {IndexName} em {CollectionName}; índice pré-existente mantido.",
                modelo.Options?.Name,
                mongoCollection.CollectionNamespace.CollectionName);
        }
    }
}
