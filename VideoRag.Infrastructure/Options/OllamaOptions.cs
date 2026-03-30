namespace VideoRag.Infrastructure.Options
{
    public class OllamaOptions
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string EmbeddingModel {  get; set; } = string.Empty;
        public string GenerationModel {  get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; }

    }
}
