using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.Extensions.VectorData;
using Microsoft.ML.Tokenizers;

namespace IngestionService;

public class Worker(
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator, 
    ILoggerFactory loggerFactory, 
    ILogger<Worker> logger, 
    VectorStore vectorStore,
    IConfiguration configuration
    ) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        const string TrackingFilePath = "tracking.txt";
        var directoryInfo = new DirectoryInfo("icm_incident_dataset");
        await File.Create(TrackingFilePath).DisposeAsync();

        var chunkerOptions = new IngestionChunkerOptions(TiktokenTokenizer.CreateForModel("gpt-4o"));
        var chunker = new SemanticSimilarityChunker(embeddingGenerator, chunkerOptions);

        
        using var vectorStoreWriter = new VectorStoreWriter<string>(vectorStore, 384, new VectorStoreWriterOptions()
        {
            CollectionName = "data-icm-chunks",
            DistanceFunction = configuration.GetValue<string>("vectorFunction"),
            IncrementalIngestion = true
        });

        using var pipeline = new IngestionPipeline<string>(
            reader: new IcmReader(),
            chunker: chunker,
            writer: vectorStoreWriter,
            loggerFactory: loggerFactory);

        while (!stoppingToken.IsCancellationRequested)
        {
            var processedFiles = (await File.ReadAllLinesAsync(TrackingFilePath, stoppingToken)).ToHashSet();
            var fileToProcess = directoryInfo.EnumerateFiles("*.md")
                .Where(file => !processedFiles.Contains(file.FullName))
                .ToList();

            if (fileToProcess.Count == 0)
            {
                await Task.Delay(1000, stoppingToken);
                continue;
            }

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                logger.LogInformation("Files to process: {files}", string.Join(", ", fileToProcess.Select(x => x.Name)));
            }

            await foreach (var result in pipeline.ProcessAsync(fileToProcess, stoppingToken))
            {
                if(!result.Succeeded)
                {
                    logger.LogError("Failed to process file: {file}", result.DocumentId);
                }
            }
                
            await File.AppendAllLinesAsync(TrackingFilePath, fileToProcess.Select(x => x.FullName), stoppingToken);

            await Task.Delay(1000, stoppingToken);
        }
    }
    
    public class IcmReader : IngestionDocumentReader
    {
        private readonly MarkdownReader _markdownReader = new();
        public override Task<IngestionDocument> ReadAsync(Stream source, string identifier, string mediaType, CancellationToken cancellationToken = default)
        {
            Debug.WriteLine(identifier);
            Debug.WriteLine(mediaType);
            return _markdownReader.ReadAsync(source, identifier, mediaType, cancellationToken);
        }
    }
}