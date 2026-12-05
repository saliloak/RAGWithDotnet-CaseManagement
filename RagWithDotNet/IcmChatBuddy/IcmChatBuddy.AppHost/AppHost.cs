var builder = DistributedApplication.CreateBuilder(args);
var ollama = builder.AddOllama("ollama").WithDataVolume();
var chatModel = ollama.AddModel("chat", "llama3.2");
var embeddings = ollama.AddModel("embeddings", "all-minilm");


// Store the database inside the AppHost project (data/vectors.db) instead of a random
// temp file, so it survives restarts and is easy to find.
var vectorStoreDirectory = Path.Combine(builder.AppHostDirectory, "data");
Directory.CreateDirectory(vectorStoreDirectory);

var vectorStore = builder
    .AddSqlite("vector-store", databasePath: vectorStoreDirectory, databaseFileName: "vectors.db")
    .WithSqliteWeb();

var cache = builder.AddRedis("cache").WithDbGate();

// Can uncomment this if needing ChatGPT like interface using open web ui
// builder.AddContainer("open-webui", "ghcr.io/open-webui/open-webui", "main")
//     .WithHttpEndpoint(port: 3000, targetPort: 8080, name: "http")
//     .WithEnvironment("OLLAMA_BASE_URL", ollama.GetEndpoint("http"))
//     .WithLifetime(ContainerLifetime.Persistent)
//     .WaitFor(ollama);

builder
    .AddDotnetProject("icmchatapi", "../../IcmChatAPI/IcmChatAPI.csproj")
    .WithReference(chatModel)
    .WithReference(vectorStore)
    .WithReference(embeddings)
    .WithReference(cache)
    .WaitFor(chatModel)
    .WaitFor(vectorStore)
    .WaitFor(embeddings)
    .WaitFor(cache);

builder
    .AddDotnetProject("ingestionservice", "../../IngestionService/IngestionService.csproj")
    .WithReference(embeddings)
    .WithReference(vectorStore)
    .WaitFor(embeddings)
    .WaitFor(vectorStore);

builder
    .Build()
    .Run();

