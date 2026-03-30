using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Application.Conversation;
using VideoRag.Application.Interfaces;
using VideoRag.Application.Options;
using VideoRag.Domain.Interfaces;
using VideoRag.Domain.ValueObjects;

namespace VideoRag.Application.UseCases
{
    public class AskQuestionUseCase
    {
        private readonly IEmbeddingService _embeddingService;
        private readonly IVectorStore _vectorStore;
        private readonly IGenerationService _generationService;
        private readonly IOptions<RagOptions> _ragOptions;
        private readonly ILogger<AskQuestionUseCase> _logger;
        private readonly IConversationMemory _memory;
        private readonly IIntentClassifier _intentClassifier;

        public AskQuestionUseCase(
            IEmbeddingService embeddingService,
            IVectorStore vectorStore,
            IGenerationService generationService,
            IOptions<RagOptions> ragOptions,
            ILogger<AskQuestionUseCase> logger,
            IConversationMemory memory,
            IIntentClassifier intentClassifier)
        {
            _embeddingService = embeddingService;
            _vectorStore = vectorStore;
            _generationService = generationService;
            _ragOptions = ragOptions;
            _logger = logger;
            _memory = memory;
            _intentClassifier = intentClassifier;
        }

        public async Task<string> ExecuteAsync(string question, CancellationToken ct, string conversationId)
        {
            var options = _ragOptions.Value;

            var history = _memory.Get(conversationId);

            var queryVector = await _embeddingService.CreateEmbeddingAsync(question, ct);
            var searchResults = await _vectorStore.SearchAsync(queryVector, options.TopK, ct);

            var logChunks = searchResults
              .Select(c => new
              {
                  Id = c.Chunk?.Id,
                  c.Score,
                  Preview = c.Chunk?.Text is { Length: > 0 } text
                        ? text[..Math.Min(200, text.Length)]
                        : string.Empty
              })
              .ToList();

            _logger.LogInformation(
            "Question: {Question}. RetrievedChunks {@Chunks}",
            question,
            logChunks);

            if (!searchResults.Any())
            {
                return "Не найдено релевантной информации.";
            }

            var contextBuilder = new StringBuilder();
            int currentLength = 0;

            foreach (var chunk in searchResults)
            {
                if (currentLength + chunk.Chunk.Text.Length > options.MaxContextCharacters)
                    break;

                contextBuilder.AppendLine(chunk.Chunk.Text);
                contextBuilder.AppendLine("---");

                currentLength += chunk.Chunk.Text.Length;
            }
            var context = contextBuilder.ToString();
            //var context = string.Join(
            //    "\n\n---\n\n",
            //    searchResults.Select(r =>
            //    $"Видео: {r.Chunk.VideoName}\n" +
            //    $"Позиция: {r.Chunk.Timestamp}\n + " +
            //    $"{r.Chunk.Text}")
            //    );

            var historyText = string.Join("\n",
                history.Select(m => $"{m.Role}:{m.Content}"));

            var prompt = $"""
            Ты интеллектуальный помощник по видео.

            Используй предоставленный контекст как основной источник информации,
            если он релевантен вопросу.

            Если контекст частично релевантен — дополни ответ своими знаниями.

            Если контекст не относится к вопросу —
            игнорируй его и ответь нормально.

            Никогда не говори:
            - "на основе контекста"
            - "в предоставленных данных"
            - "недостаточно информации"
            - "в видео нет данных"

            Если пользователь просто здоровается или пишет вне темы видео —
            ответь естественно и дружелюбно.

            Conversation history:
            {historyText}

            Контекст:
            {context}

            Вопрос:
            {question}

            Ответ:
            """;

            var answer = await _generationService.GenerateAsync(prompt, ct);

            _memory.Add(conversationId, new Conversation.ConversationMessage
            {
                Role = "user",
                Content = answer
            });

            _memory.Add(conversationId, new Conversation.ConversationMessage
            {
                Role = "assistant",
                Content = answer
            });

            return answer;
        }
        //public async IAsyncEnumerable<string> ExecuteStreamAsync(
        //string conversationId,
        //string question,
        //[EnumeratorCancellation] CancellationToken cancellation = default)
        //{
        //    var options = _ragOptions.Value;
        //    var history = _memory.Get(conversationId);

        //    var embedding = await _embeddingService.CreateEmbeddingAsync(question);

        //    var chunks = await _vectorStore.SearchAsync(
        //        embedding,
        //        options.TopK);

        //    var logChunks = chunks
        //      .Select(c => new
        //      {
        //          Id = c.Chunk?.Id,
        //          c.Score,
        //          Preview = c.Chunk?.Text is { Length: > 0 } text
        //                ? text[..Math.Min(200, text.Length)]
        //                : string.Empty
        //      })
        //      .ToList();

        //    _logger.LogInformation(
        //    "Вопросы: {Question}. Извлеченные кусочки: {@Chunks}",
        //    question,
        //    logChunks);


        //    string context = "";

        //    if (chunks.Any())
        //    {
        //        var maxScore = chunks.Max(d => d.Score);

        //        if (maxScore >= 0.65)
        //        {
        //            context = BuildLimitedContext(
        //                chunks,
        //                options.MaxContextCharacters);
        //        }
        //    }

        //    //var context = BuildLimitedContext(chunks, options.MaxContextCharacters);

        //    var historyText = string.Join("\n",
        //        history.Select(m => $"{m.Role}: {m.Content}"));
        //    var prompt = BuildPromt(historyText, context, question);

        //    var fullAnswer = new StringBuilder();

        //    await foreach (var token in _generationService.GenerateStreamAsync(prompt, cancellation))
        //    {
        //        fullAnswer.Append(token);
        //        yield return token;
        //    }

        //    // сохраняем в память ПОСЛЕ завершения стрима
        //    _memory.Add(conversationId, new ConversationMessage
        //    {
        //        Role = "user",
        //        Content = question
        //    });

        //    _memory.Add(conversationId, new ConversationMessage
        //    {
        //        Role = "assistant",
        //        Content = fullAnswer.ToString()
        //    });
        //}
        public async IAsyncEnumerable<string> ExecuteStreamAsync(
       string conversationId,
       string question,
       [EnumeratorCancellation] CancellationToken cancellation = default)
        {
            var intent = await _intentClassifier
                .ClassifyAsync(question, cancellation);

            if (intent == Common.QuestionIntent.SmallTalk ||
                intent == Common.QuestionIntent.Other)
            {
                await foreach (var token in ChatPipeline(
                    conversationId,
                    question,
                    cancellation))
                {
                    yield return token;
                }
                yield break;
            }
            await foreach (var token in RagPipeline(
                conversationId,
                question,
                cancellation))
            {
                yield return token;
            }
        }

        private async IAsyncEnumerable<string> RagPipeline(
            string conversationId,
            string question,
            [EnumeratorCancellation] CancellationToken cancellation)
        {
            var options = _ragOptions.Value;

            var history = _memory
                .Get(conversationId)
                .TakeLast(6)
                .ToList();
          
            var embedding = await _embeddingService
                .CreateEmbeddingAsync(question);
         
            var chunks = await _vectorStore.SearchAsync(
                embedding,
                options.TopK);

            string context = string.Empty;

            if (chunks.Any())
            {
                var maxScore = chunks.Max(c => c.Score);
             
                if (maxScore >= 0.6)
                {
                    context = BuildLimitedContext(
                        chunks,
                        options.MaxContextCharacters);
                }
            }
                       
            var historyBuilder = new StringBuilder();

            foreach (var message in history)
            {
                historyBuilder
                    .Append(message.Role)
                    .Append(": ")
                    .AppendLine(message.Content);
            }

            var historyText = historyBuilder.ToString();
          
            var prompt = BuildRagPrompt(historyText, context, question);

            var fullAnswer = new StringBuilder();
            
            await foreach (var token in _generationService
                .GenerateStreamAsync(prompt, cancellation))
            {
                fullAnswer.Append(token);
                yield return token;
            }
            _memory.Add(conversationId, new ConversationMessage
            {
                Role = "user",
                Content = question
            });

            _memory.Add(conversationId, new ConversationMessage
            {
                Role = "assistant",
                Content = fullAnswer.ToString()
            });
        }

        private string BuildRagPrompt(string historyText, string context, string question)
        {
            return $"""
            Ты эксперт по данным которые у тебя есть.
            Отвечай ТОЛЬКО на основе предоставленного контекста.
            Если информации недостаточно — скажи, что в базе нет данных.
            Отвечай всегда на русском языке.            

            Контекст:
            {context}

            История разговоров:
            {historyText}

            Вопрос:
            {question}

            Ответ:
            """;
        }

        private async IAsyncEnumerable<string> ChatPipeline(
            string conversationId,
            string question,
            [EnumeratorCancellation] CancellationToken cancellation)
        {
            var history = _memory.Get(conversationId);
            var historyText = string.Join("\n",
                history.Select(m => $"{m.Role}: {m.Content}"));

            var prompt = BuildPromt(historyText, question, question);

            var fullAnswer = new StringBuilder();

            await foreach (var token in _generationService.GenerateStreamAsync(prompt, cancellation))
            {
                fullAnswer.Append(token);
                yield return token;
            }
            
            _memory.Add(conversationId, new ConversationMessage
            {
                Role = "user",
                Content = question
            });

            _memory.Add(conversationId, new ConversationMessage
            {
                Role = "assistant",
                Content = fullAnswer.ToString()
            });
        }

        private string BuildPromt(string historyText, string context, string question)
        {
            return $"""
            Ты интеллектуальный помощник.

            Отвечай всегда на русском языке.

            Отвечай на вопрос основываясь на свои знания и знания в интернете.

            Можешь отвечать в свободном стиле, так чтобы пользователь смог понять ответ.

            Если пользователь просто здоровается или пишет вне темы видео —
            ответь естественно и дружелюбно.

            История разговоров:
            {historyText}

            Контекст:
            {context}

            Вопрос:
            {question}

            Ответ:
            """;
        }

        private string BuildLimitedContext(
            IEnumerable<SearchResult> searchResults,
            int maxCharacters)
        {
            var contextBuilder = new StringBuilder();
            var currentLength = 0;

            foreach (var chunk in searchResults)
            {
                var text = chunk.Chunk.Text;

                if (currentLength + text.Length > maxCharacters)
                    break;

                contextBuilder.AppendLine(text);
                contextBuilder.AppendLine("---");

                currentLength += text.Length;
            }

            return contextBuilder.ToString();
        }

    }
}
