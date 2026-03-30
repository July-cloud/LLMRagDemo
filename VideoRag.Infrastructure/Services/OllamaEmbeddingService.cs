using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http.Json;
using VideoRag.Domain.Interfaces;

namespace VideoRag.Infrastructure.Services
{
    public class OllamaEmbeddingService : IEmbeddingService
    {
        private readonly HttpClient _httpClient;
        public OllamaEmbeddingService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        public async Task<float[]> CreateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "/api/embeddings",
                new
                {
                    model = "nomic-embed-text",
                    prompt = text
                },
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<OllamaEmbeddingResponce>(cancellationToken: cancellationToken);

            return result?.Embedding ?? throw new Exception("Embedding response is null");
        }

        public async Task<List<float[]>> CreateEmbeddingsAsync(
            List<string> texts,
            CancellationToken cancellationToken = default)
        {
            var semaphore = new SemaphoreSlim(4); 
            var tasks = texts.Select(async text =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    return await CreateEmbeddingAsync(text, cancellationToken);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var results = await Task.WhenAll(tasks);
            return results.ToList();
        }

        private class OllamaEmbeddingResponce
        {
            public float[] Embedding { get; set; } = Array.Empty<float>();
        }
    }
}
