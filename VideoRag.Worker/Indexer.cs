using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Domain.Entities;
using VideoRag.Domain.Interfaces;

namespace VideoRag.Worker
{
    public class Indexer
    {
        private readonly IEmbeddingService _embeddingService;
        private readonly IVectorStore _vectorStore;

        public Indexer(IEmbeddingService embeddingService, IVectorStore vectorStore)
        {
            _embeddingService = embeddingService;
            _vectorStore = vectorStore;
        }

        public async Task RunAsync()
        {
            Console.WriteLine("Creating collection...");
            await CreateCollectionIfNotExists();

            Console.WriteLine("Reading transcript...");
            var text = await File.ReadAllTextAsync("D:\\C#\\VideoRagDemo\\VideoRag.Worker\\Data\\transcript.txt");

            Console.WriteLine("Splitting into chunks...");
            var chunks = SplitIntoChunks(text, 800, 150);

            foreach (var chunk in chunks)
            {
                Console.WriteLine("Embedding chunk...");
                var vector = await _embeddingService.CreateEmbeddingAsync(chunk.Text);

                Console.WriteLine("Uploading to Qdrant...");
                await _vectorStore.UpsertAsync(chunk, vector);
            }
        }

        private List<VideoChunk> SplitIntoChunks(string text, int chunkSize, int overlap)
        {
            var result = new List<VideoChunk>();

            int index = 0;
            while (index < text.Length)
            {
                int length = Math.Min(chunkSize, text.Length - index);
                var chunkText = text.Substring(index, length);

                result.Add(new VideoChunk(
                    chunkText,
                    "DemoVideo",
                    $"Position{index}"
                    ));
                index += chunkSize - overlap;
            }
            return result;
        }

        private async Task CreateCollectionIfNotExists()
        {
            using var http = new HttpClient()
            {
                BaseAddress = new Uri("http://localhost:6333")
            };

            var response = await http.PutAsJsonAsync(
                "/collections/video_chunks",
                new
                {
                    vectors = new
                    {
                        size = 768,
                        distance = "Cosine"
                    }
                });
        }
    }
}
