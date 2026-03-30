using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Domain.Interfaces;

namespace VideoRag.Domain.Interfaces
{
    public interface IGenerationService
    {
        Task<string> GenerateAsync(
            string prompt,
            CancellationToken cancellationToken = default);
        Task<string> GenerateAsync(
            string prompt,
            double temperature,
            CancellationToken cancellationToken = default);

        IAsyncEnumerable<string> GenerateStreamAsync(
            string prompt,
            CancellationToken cancellationToken = default);
    }
}
