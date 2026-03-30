namespace VideoRag.Application.Options
{
    public class RagOptions
    {
        public int TopK { get; set; } = 5;

        public int MaxContextCharacters { get; set; } = 4000;
    }
}
