namespace VideoRag.Api.Contracts
{
    public class AskRequest
    {
        public string Question { get; set; } = default!;
        public string ConversationId { get; set; } = default!;
    }
}
