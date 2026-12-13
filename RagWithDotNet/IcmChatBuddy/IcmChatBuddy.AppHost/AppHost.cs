using Microsoft.Extensions.VectorData;

var builder = DistributedApplication.CreateBuilder(args);

bool useAzure = true;

string vectorFunction = useAzure ? DistanceFunction.CosineSimilarity : DistanceFunction.CosineDistance;

var cache = builder.AddRedis("cache").WithDbGate();
var ollama = builder.AddOllama("ollama").WithDataVolume();

var embeddings = ollama.AddModel("embeddings", "all-minilm");

if (useAzure)
{
    var existingAzureSearch = builder.AddParameter("existingAzureSearch");
    var existingFoundry = builder.AddParameter("existingFoundry");
    var existingRg = builder.AddParameter("existingIcmBuddyRg");
    
    var azureSearch = builder
        .AddAzureSearch("azure-search")
        .AsExisting(existingAzureSearch,existingRg);
    
    var foundry = builder
        .AddAzureAIFoundry("foundry")
        .AsExisting(existingFoundry, existingRg);
    
    builder
        .AddDotnetProject("icmchatapi", "../../IcmChatAPI/IcmChatAPI.csproj")
        .WithReference(foundry)
        .WithReference(embeddings)
        .WithReference(cache)
        .WithReference(azureSearch)
        .WithEnvironment("useAzure",useAzure.ToString())
        .WaitFor(foundry)
        .WaitFor(embeddings)
        .WaitFor(cache)
        .WaitFor(azureSearch);

    builder
        .AddDotnetProject("ingestionservice", "../../IngestionService/IngestionService.csproj")
        .WithReference(embeddings)
        .WithReference(azureSearch)
        .WithEnvironment("useAzure",useAzure.ToString())
        .WithEnvironment("vectorFunction", vectorFunction)
        .WaitFor(embeddings)
        .WaitFor(azureSearch);
}
else
{
    // Store the database inside the AppHost project (data/vectors.db) instead of a random
    // temp file, so it survives restarts and is easy to find.
    var vectorStoreDirectory = Path.Combine(builder.AppHostDirectory, "data");
    Directory.CreateDirectory(vectorStoreDirectory);

    var vectorStore = builder
        .AddSqlite("vector-store", databasePath: vectorStoreDirectory, databaseFileName: "vectors.db")
        .WithSqliteWeb();
    
    var chatModel = ollama.AddModel("chat", "llama3.2");

    builder
        .AddDotnetProject("icmchatapi", "../../IcmChatAPI/IcmChatAPI.csproj")
        .WithReference(chatModel)
        .WithReference(vectorStore)
        .WithReference(embeddings)
        .WithReference(cache)
        .WithEnvironment("useAzure",useAzure.ToString())
        .WaitFor(chatModel)
        .WaitFor(vectorStore)
        .WaitFor(embeddings)
        .WaitFor(cache);

    builder
        .AddDotnetProject("ingestionservice", "../../IngestionService/IngestionService.csproj")
        .WithReference(embeddings)
        .WithReference(vectorStore)
        .WithEnvironment("useAzure",useAzure.ToString())
        .WithEnvironment("vectorFunction", vectorFunction)
        .WaitFor(embeddings)
        .WaitFor(vectorStore);
}



// Can uncomment this if needing ChatGPT like interface using open web ui
// builder.AddContainer("open-webui", "ghcr.io/open-webui/open-webui", "main")
//     .WithHttpEndpoint(port: 3000, targetPort: 8080, name: "http")
//     .WithEnvironment("OLLAMA_BASE_URL", ollama.GetEndpoint("http"))
//     .WithLifetime(ContainerLifetime.Persistent)
//     .WaitFor(ollama);

builder
    .Build()
    .Run();

