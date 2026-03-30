using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VideoRag.Domain.Entities;
using VideoRag.Domain.Interfaces;

public class IngestionWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<IngestionWorker> _logger;

    public IngestionWorker(
        IServiceProvider services,
        ILogger<IngestionWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var dataFolder = Path.Combine(
            AppContext.BaseDirectory,
            "Data");

        Directory.CreateDirectory(dataFolder);

        _logger.LogInformation("Ingestion worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            var files = Directory.GetFiles(dataFolder, "*.txt");

            foreach (var file in files)
            {
                await ProcessFileAsync(file, stoppingToken);
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task ProcessFileAsync(
        string file,
        CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var embeddingService = scope.ServiceProvider
            .GetRequiredService<IEmbeddingService>();
        var vectorStore = scope.ServiceProvider
            .GetRequiredService<IVectorStore>();

        var videoId = Path.GetFileNameWithoutExtension(file);

        _logger.LogInformation("Processing {VideoId}", videoId);

        // 1️⃣ Удаляем старые данные
        await vectorStore.DeleteByVideoIdAsync(videoId);

        var text = await File.ReadAllTextAsync(file, ct);

        var chunks = SplitIntoChunks(text, 800, 150, videoId);

        // 2️⃣ Батч embedding
        var texts = chunks.Select(c => c.Text).ToList();
        var vectors = await embeddingService
            .CreateEmbeddingsAsync(texts);

        // 3️⃣ Батч insert
        await vectorStore.UpsertBatchAsync(chunks, vectors);

        // 4️⃣ Перемещаем в Processed
        var processedFolder = Path.Combine(
            AppContext.BaseDirectory,
            "Processed");

        Directory.CreateDirectory(processedFolder);

        File.Move(
            file,
            Path.Combine(processedFolder, Path.GetFileName(file)),
            overwrite: true);

        _logger.LogInformation("{VideoId} indexed", videoId);
    }

    private List<VideoChunk> SplitIntoChunks(
        string text,
        int chunkSize,
        int overlap,
        string videoId)
    {
        var result = new List<VideoChunk>();
        int index = 0;

        while (index < text.Length)
        {
            int length = Math.Min(chunkSize, text.Length - index);

            var chunkText = text.Substring(index, length);

            result.Add(new VideoChunk(
                chunkText,
                videoId,
                $"pos_{index}"
            ));

            index += chunkSize - overlap;
        }

        return result;
    }
}
