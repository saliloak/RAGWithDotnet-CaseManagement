using Azure.Search.Documents.Indexes;
using CommunityToolkit.VectorData.AzureAISearch;
using IcmChatAPI.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace IcmChatAPI;

public static class Extensions
{
    public static IServiceCollection AddIcmAzureSearchCollection(this IServiceCollection services, string name)
    {
        services.AddSingleton<VectorStoreCollection<string,IcmChunk>>(sp =>
                {
                    var indexClient = sp.GetRequiredService<SearchIndexClient>();
                    return new AzureAISearchCollection<string, IcmChunk>(indexClient,name, new AzureAISearchCollectionOptions()
                    {
                        EmbeddingGenerator = sp.GetRequiredService<IEmbeddingGenerator>()
                    });
                }
            );
        return services;
    }
}