using IcmChatAPI;
using IcmChatAPI.Models;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder
    .AddOllamaApiClient("embeddings")
    .AddEmbeddingGenerator()
    .UseOpenTelemetry(configure:c => c.EnableSensitiveData = builder.Environment.IsDevelopment());

bool useAzure = builder.Configuration.GetValue<bool>("useAzure");
if (useAzure)
{
    builder.AddAzureSearchClient("azure-search");
    builder.Services.AddIcmAzureSearchCollection("data-icm-chunks").AddOpenTelemetry();

    builder.AddAzureChatCompletionsClient("foundry")
        .AddChatClient("gpt-5.2")
        .UseFunctionInvocation()
        .UseDistributedCache()
        .UseOpenTelemetry(configure:c => c.EnableSensitiveData = builder.Environment.IsDevelopment());
}
else
{
    string sqlLiteConnectionString = builder
        .Configuration
        .GetConnectionString("vector-store") 
                                     ?? throw new InvalidOperationException("Missing connection string for vector store.");
    
    builder
        .Services
        .AddSqliteCollection<string,IcmChunk>(name: "data-icm-chunks", connectionString: sqlLiteConnectionString);
    
    builder
        .AddOllamaApiClient("chat")
        .AddChatClient()
        .UseFunctionInvocation()
        .UseDistributedCache()
        .UseOpenTelemetry(configure:c => c.EnableSensitiveData = builder.Environment.IsDevelopment());
}

builder.AddRedisDistributedCache("cache");

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
#pragma warning disable EXTEXP0001
builder.Services.AddOllamaResilianceHandlers();
#pragma warning restore EXTEXP0001

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUi(options =>
    {
        options.DocumentPath = "/openapi/v1.json";
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();