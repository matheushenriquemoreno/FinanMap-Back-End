using Domain.Entity;
using Infra.Configure.Env;
using Infra.Data.Mongo.Config.Interface;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Infra.Data.Mongo.Mappings;

public class UsuarioMapping : IMongoMapping
{
    private static ILogger _logger = NullLogger.Instance;

    internal static void ConfigureLogger(ILogger logger)
    {
        _logger = logger;
    }

    public void RegisterMap(IMongoClient mongoClient)
    {
        BsonClassMap.TryRegisterClassMap<Usuario>(cm =>
        {
            cm.AutoMap();
            cm.MapMember(x => x.Email).SetIsRequired(true);
            cm.MapMember(x => x.Nome).SetIsRequired(true);
            cm.MapMember(x => x.AvatarId).SetDefaultValue(Usuario.AvatarPadrao);
            cm.MapMember(x => x.ReceberNotificacoesCustosFixos).SetDefaultValue(true);
            cm.MapMember(x => x.PermitirMarcarComoPagaEmMesesFuturos).SetDefaultValue(false);
        });

        if (mongoClient is null)
            return;

        var mongoDatabase = mongoClient.GetDatabase(MongoDBSettings.DataBaseName);
        IMongoCollection<Usuario> mongoCollection = mongoDatabase.GetCollection<Usuario>(nameof(Usuario));
        CriarIndexEmailUnico(mongoCollection);
    }

    private static void CriarIndexEmailUnico(IMongoCollection<Usuario> mongoCollection)
    {
        try
        {
            var indexKeys = Builders<Usuario>.IndexKeys.Ascending(x => x.Email);
            var options = new CreateIndexOptions
            {
                Background = true,
                Unique = true,
                Name = "ix_usuario_email_unique"
            };

            mongoCollection.Indexes.CreateOne(new CreateIndexModel<Usuario>(indexKeys, options));
        }
        catch (MongoCommandException ex) when (ex.Code is 85 or 86 or 11000)
        {
            _logger.LogWarning(
                ex,
                "Não foi possível criar o índice único de e-mail na coleção {CollectionName} (verifique índices existentes ou registros duplicados legados).",
                mongoCollection.CollectionNamespace.CollectionName);
        }
    }
}
