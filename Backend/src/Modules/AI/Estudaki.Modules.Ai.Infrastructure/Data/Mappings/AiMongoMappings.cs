using Estudaki.Modules.Ai.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace Estudaki.Modules.Ai.Infrastructure.Data.Mappings;

/// <summary>MongoDB mappings of the module, kept out of the domain entities (principle II).</summary>
public static class AiMongoMappings
{
    private static readonly Lock Gate = new();
    private static bool _isRegistered;

    public static void RegisterMappings()
    {
        lock (Gate)
        {
            if (_isRegistered) return;

            // Unknown fields are ignored so that an older image can read what a newer one wrote (#42, R16).
            BsonClassMap.RegisterClassMap<AIPrompt>(map =>
            {
                map.AutoMap();
                map.SetIgnoreExtraElements(true);
            });

            BsonClassMap.RegisterClassMap<AIPromptVersion>(map =>
            {
                map.AutoMap();
                map.SetIgnoreExtraElements(true);
            });

            BsonClassMap.RegisterClassMap<AIPromptChange>(map =>
            {
                map.AutoMap();
                map.SetIgnoreExtraElements(true);
                map.MapMember(change => change.Reason)
                    .SetSerializer(new EnumSerializer<AIPromptChangeReason>(BsonType.String));
            });

            _isRegistered = true;
        }
    }
}
