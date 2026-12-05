using IngestionService;
using Microsoft.Extensions.AI;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder
    .AddOllamaApiClient("embeddings").AddEmbeddingGenerator()
    .UseOpenTelemetry(configure:c => c.EnableSensitiveData = builder.Environment.IsDevelopment());

var sqliteConnectionString = builder.Configuration.GetConnectionString("vector-store");
builder.Services.AddSqliteVectorStore(_ => sqliteConnectionString ?? throw new InvalidOperationException("Missing connection string for vector store."));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();