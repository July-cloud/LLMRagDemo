using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Application.Common;
using VideoRag.Application.Interfaces;
using VideoRag.Domain.Interfaces;

namespace VideoRag.Infrastructure.Services
{
    public class IntentClassifier : IIntentClassifier
    {
        private readonly IGenerationService _generationService;

        public IntentClassifier(IGenerationService generationService)
        {
            _generationService = generationService;
        }

        public async Task<QuestionIntent> ClassifyAsync(string question, CancellationToken cancellationToken)
        {
            var prompt = $"""
        You are an intent classifier.

        Classify the user message into one of these categories:

        - SmallTalk (greetings, casual chat, simple conversation)
        - Knowledge (questions requiring factual or video-based answer)
        - Other (commands, unclear requests)

        Respond ONLY with one word:
        SmallTalk, Knowledge, or Other.

        User message:
        {question}
        """;

            var response = await _generationService.GenerateAsync(
                prompt,
                temperature: 0,
                cancellationToken: cancellationToken);
            return response.Trim() switch
            {
                "SmallTalk" => QuestionIntent.SmallTalk,
                "Knowledge" => QuestionIntent.Knowledge,
                _ => QuestionIntent.Other
            };
        }
    }
}
