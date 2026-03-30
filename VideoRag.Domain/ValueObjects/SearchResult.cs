using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Domain.Entities;

namespace VideoRag.Domain.ValueObjects
{
    public class SearchResult
    {
        public VideoChunk Chunk { get; }
        public float Score { get; }

        public SearchResult(VideoChunk chunk, float score)
        {
            Chunk = chunk;
            Score = score;
        }
    }
}
