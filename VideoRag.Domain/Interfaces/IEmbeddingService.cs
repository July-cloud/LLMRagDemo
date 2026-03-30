using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VideoRag.Domain.Interfaces
{
    public interface IEmbeddingService
    {
        Task<float[]> CreateEmbeddingAsync(string text, CancellationToken cancellationToken = default);
        Task<List<float[]>> CreateEmbeddingsAsync(
        List<string> texts, CancellationToken cancellationToken = default);
    }
}
