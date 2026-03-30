using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using VideoRag.Domain.Entities;
using VideoRag.Domain.Interfaces;
using VideoRag.Domain.ValueObjects;

namespace VideoRag.Infrastructure.Services
{
    public class QdrantVectorStore : IVectorStore
    {
        private readonly HttpClient _httpClient;
        private const string CollectionName = "video_chunks";

        public QdrantVectorStore(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        public async Task<IReadOnlyList<SearchResult>> SearchAsync(float[] queryVector, int topK, CancellationToken cancellationToken = default)
        {
            var request = new
            {
                vector = queryVector,
                limit = topK,
                with_payload = true
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"/collections/{CollectionName}/points/search",
                request,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<QdrantSearchResponse>(cancellationToken: cancellationToken);

            return result?.Result?
                .Select(r => new SearchResult(
                    new VideoChunk(
                        r.Payload.Text,
                        r.Payload.VideoName,
                        r.Payload.Timestamp),
                    r.Score))
                .ToList() ?? new List<SearchResult>();
        }
       

        public async Task UpsertAsync(VideoChunk chunk, float[] vector, CancellationToken cancellationToken = default)
        {
            var payload = new
            {
                points = new[]
                {
                    new
                    {
                        id = chunk.Id,
                        vector = vector,
                        payload = new
                        {
                            text = chunk.Text,
                            videoName = chunk.VideoName,
                            timestamp = chunk.Timestamp,
                            videoId = chunk.VideoId
                        }
                    }
                }
            };

            var response = await _httpClient.PutAsJsonAsync(
                $"/collections/{CollectionName}/points",
                payload,
                cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task DeleteByVideoIdAsync(string videoId, CancellationToken cancellationToken = default)
        {
            var request = new
            {
                filter = new
                {
                    must = new[]
          {
                new
                {
                    key = "videoId",
                    match = new
                    {
                        value = videoId
                    }
                }
            }
                }
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"/collections/{CollectionName}/points/delete",
                request, 
                cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task UpsertBatchAsync(
            List<VideoChunk> chunks,
            List<float[]> vectors,
            CancellationToken cancellationToken = default)
        {
            if (chunks.Count != vectors.Count)
                throw new ArgumentException("Chunks count must match vectors count");

            var points = chunks
                .Select((chunk, index) => new
                {
                    id = chunk.Id,
                    vector = vectors[index],
                    payload = new
                    {
                        text = chunk.Text,
                        videoName = chunk.VideoName,
                        timestamp = chunk.Timestamp,
                        videoId = chunk.VideoId
                    }
                })
                .ToArray();

            var payload = new { points };

            var response = await _httpClient.PutAsJsonAsync(
                $"/collections/{CollectionName}/points",
                payload,
                cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        private class QdrantSearchResponse
        {
            public List<QdrantPoint>? Result { get; set; }
        }
        private class QdrantPoint
        {
            public float Score { get; set; }
            public Payload Payload { get; set; } = default!;
        }
        private class Payload
        {
            public string VideoName { get; set; } = string.Empty;
            public string Timestamp { get; set; } = string.Empty;
            public string Text { get; set; } = string.Empty;
        }
    }
}
