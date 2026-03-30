using Microsoft.Extensions.Options;
using VideoRag.Api.Contracts;
using VideoRag.Api.Telegram;
using VideoRag.Application.Interfaces;
using VideoRag.Application.Options;
using VideoRag.Application.UseCases;
using VideoRag.Domain.Interfaces;
using VideoRag.Infrastructure.Concurrent;
using VideoRag.Infrastructure.Options;
using VideoRag.Infrastructure.Services;
using Serilog;
using Serilog.Events;

//#region
//Log.Logger = new LoggerConfiguration()
//    .MinimumLevel.Information()

//    // Microsoft noise filtering
//    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
//    .MinimumLevel.Override("System", LogEventLevel.Warning)

//    // Context enrichment (очень важно для AI logs)
//    .Enrich.FromLogContext()

//    // All logs
//    .WriteTo.File(
//        "logs/log-.txt",
//        rollingInterval: RollingInterval.Day,
//        retainedFileCountLimit: 30)

//    // Error logs only
//    .WriteTo.File(
//        "logs/error-.txt",
//        rollingInterval: RollingInterval.Day,
//        restrictedToMinimumLevel: LogEventLevel.Error)

//    .CreateLogger();
////#endregion
var builder = WebApplication.CreateBuilder(args);

//builder.Host.UseSerilog();

builder.Services.Configure<OllamaOptions>(
    builder.Configuration.GetSection("Ollama"));

builder.Services.Configure<QdrantOptions>(
    builder.Configuration.GetSection("Qdrant"));

builder.Services.Configure<RagOptions>(
    builder.Configuration.GetSection("Rag"));

builder.Services.Configure<TelegramOptions>(
    builder.Configuration.GetSection("Telegram"));

builder.Services.AddHostedService<TelegramBotService>();


builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

builder.Services.AddHttpClient<IGenerationService, OllamaGenerationService>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

builder.Services.AddHttpClient<IVectorStore, QdrantVectorStore>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<QdrantOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
});



builder.Services.AddTransient<AskQuestionUseCase>();
builder.Services.AddSingleton<IConversationMemory, InMemoryConversationMemory>();
builder.Services.AddScoped<IIntentClassifier, IntentClassifier>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapPost("/ask", async (
    AskRequest request,
    AskQuestionUseCase useCase,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Question))
        return Results.BadRequest("Question is required.");
    var answer = await useCase.ExecuteAsync(
        request.Question,
        cancellationToken,
        request.ConversationId);

    return Results.Ok(new { answer });
});

app.MapPost("/ask-stream", async (
    AskQuestionUseCase useCase,
    HttpResponse response,
    AskRequest request,
    CancellationToken ct) =>
{
    response.ContentType = "text/plain";

    await foreach (var token in useCase.ExecuteStreamAsync(
        request.ConversationId,
        request.Question,
        ct))
    {
        await response.WriteAsync(token, ct);
        await response.Body.FlushAsync(ct);
    }
});
app.Run();


