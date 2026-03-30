using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Domain.Entities;
using VideoRag.Domain.ValueObjects;

namespace VideoRag.Domain.Interfaces
{
    public interface IVectorStore
    {
        Task UpsertAsync(VideoChunk chunk, float[] vector, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SearchResult>> SearchAsync(
            float[] queryVector,
            int topK,
            CancellationToken cancellationToken = default);
        Task DeleteByVideoIdAsync(string videoId, CancellationToken cancellationToken = default);

        Task UpsertBatchAsync(
            List<VideoChunk> chunks,
            List<float[]> vectors,
            CancellationToken cancellationToken = default);
    }
}
