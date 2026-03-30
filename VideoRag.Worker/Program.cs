using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VideoRag.Application.Conversation;
using VideoRag.Application.Interfaces;
using VideoRag.Application.UseCases;
using VideoRag.Domain.Interfaces;
using VideoRag.Infrastructure.Concurrent;
using VideoRag.Infrastructure.Services;
using VideoRag.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHostedService<IngestionWorker>();

builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:11434");
});

builder.Services.AddHttpClient<IVectorStore, QdrantVectorStore>(client =>
{
    client.BaseAddress = new Uri("http://localhost:6333");
});

builder.Services.AddHttpClient<IGenerationService, OllamaGenerationService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:11434");
});

builder.Services.AddScoped<IConversationMemory, InMemoryConversationMemory>();
builder.Services.AddScoped<IIntentClassifier, IntentClassifier>();
builder.Services.AddScoped<AskQuestionUseCase>();


var app = builder.Build();
//app.MapControllers();

app.Run();

//using var scope = app.Services.CreateScope();


//var ask = scope.ServiceProvider.GetRequiredService<AskQuestionUseCase>();

//Console.WriteLine("Ask a question:");
//var question = Console.ReadLine();
//CancellationToken ct = default;
//var conversationId = Guid.NewGuid().ToString();
//var answer = await ask.ExecuteAsync(question, ct, conversationId);

//Console.WriteLine("\nAnswer:");
//Console.WriteLine(answer);

//Console.WriteLine("Indexing completed.");

