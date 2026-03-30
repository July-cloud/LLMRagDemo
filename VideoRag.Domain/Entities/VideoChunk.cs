using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VideoRag.Domain.Entities
{
    public class VideoChunk
    {
        public Guid Id { get; private set; }
        public string Text { get; private set; }
        public string VideoName { get; private set; }
        public string Timestamp {  get; private set; }
        public int VideoId { get; private set; }

        public VideoChunk(string text,  string videoName, string timestamp)
        {
            Id = Guid.NewGuid();
            Text = text??throw new ArgumentNullException(nameof(text));
            VideoName = videoName??throw new ArgumentNullException(nameof(videoName));
            Timestamp = timestamp??throw new ArgumentNullException(nameof(timestamp));
        }
    }
}
