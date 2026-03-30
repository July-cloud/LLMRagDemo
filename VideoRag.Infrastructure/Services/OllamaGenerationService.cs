using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http.Json;
using System.Text.Json;
using VideoRag.Domain.Interfaces;
using System.Runtime.CompilerServices;
using VideoRag.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace VideoRag.Infrastructure.Services
{
    public class OllamaGenerationService : IGenerationService
    {
        private readonly HttpClient _httpClient;
        private readonly OllamaOptions _options;

        public OllamaGenerationService(HttpClient httpClient, IOptions<OllamaOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "/api/generate",
                new
                {
                    model = "llama3",
                    prompt = prompt,
                    stream = false
                },
                cancellationToken);

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<OllamaGenerateResponse>(cancellationToken: cancellationToken);

            return result?.Response?? string.Empty;
        }

        public async Task<string> GenerateAsync(string prompt, double temperature, CancellationToken cancellationToken = default)
        {
            var request = new
            {
                model = _options.GenerationModel,
                prompt = prompt,
                stream = false,
                option = new
                {
                    temperature = temperature,
                }
            };

            var response = await _httpClient.PostAsJsonAsync(
                "/api/generate",
                request,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<OllamaGenerateResponse>(cancellationToken: cancellationToken);
            return result?.Response?? string.Empty;
        }

        public async IAsyncEnumerable<string> GenerateStreamAsync(
            string prompt,
            [EnumeratorCancellation]CancellationToken cancellationToken = default)
        {
            var request = new
            {
                model = _options.GenerationModel,
                prompt = prompt,
                stream = true
            };

            using var response = await _httpClient.PostAsJsonAsync(
                "/api/generate",
                request,
                cancellationToken);

            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while(!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                var json = JsonSerializer.Deserialize<OllamaStreamResponse>(line);

                if(!string.IsNullOrEmpty(json?.response))
                    yield return json.response;
            }
        }

        private class OllamaGenerateResponse
        {
            public string Response { get; set; } = string.Empty;
        }
        private class OllamaStreamResponse
        {
            public string response { get; set; } = string.Empty;
        }
    }
}
