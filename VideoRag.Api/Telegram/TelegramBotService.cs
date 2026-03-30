using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using VideoRag.Application.UseCases;
using Telegram.Bot.Types.Enums;
using VideoRag.Application.Interfaces;

namespace VideoRag.Api.Telegram
{
    public class TelegramBotService : BackgroundService
    {
        private readonly TelegramBotClient _bot;
        private readonly IServiceScopeFactory _scopeFactory;

        public TelegramBotService(
            IOptions<TelegramOptions> options,
            IServiceScopeFactory scopeFactory)
        {
            _bot = new TelegramBotClient(options.Value.BotToken);
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>()
            };

            _bot.StartReceiving(
                HandleUpdateAsync,
                HandleErrorAsync,
                receiverOptions,
                stoppingToken);

            Console.WriteLine("Telegram bot started");

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        private async Task HandleUpdateAsync(
            ITelegramBotClient bot,
            Update update,
            CancellationToken cancellationToken)
        {
            if (update.Message?.Text == null)
                return;
            var chatId = update.Message.Chat.Id;
            var conversationId = chatId.ToString();
            //var question = update.Message.Text;
            var text = update.Message.Text.Trim();

            using var scope = _scopeFactory.CreateScope();

            var ask = scope.ServiceProvider
                .GetRequiredService<AskQuestionUseCase>();
            var memory = scope.ServiceProvider
                .GetRequiredService<IConversationMemory>();

            if(text.Equals("/reset", StringComparison.OrdinalIgnoreCase))
            {
                memory.Clear(conversationId);

                await bot.SendMessage(
                    chatId: chatId,
                    text: "Память очищена.",
                    cancellationToken: cancellationToken);
                return;
            }

            await bot.SendChatAction(
                chatId: chatId,
                action: global::Telegram.Bot.Types.Enums.ChatAction.Typing,
                cancellationToken: cancellationToken);

            var sentMessage = await bot.SendMessage(
                chatId: chatId,
                text: "Думаю...",
                cancellationToken: cancellationToken);

            var fullText = "";
            var lastEdit = DateTime.UtcNow;

            await foreach (var token in ask.ExecuteStreamAsync(
                conversationId,
                text,
                cancellationToken)) 
            {
                fullText += token;

                if (fullText.Length > 4000)
                {
                    fullText = fullText[..4000] + "\n\n Ответ сокращеню";
                    break;
                }

                if((DateTime.UtcNow - lastEdit).TotalMilliseconds > 500)
                {
                    await bot.EditMessageText(
                        chatId: chatId,
                        messageId: sentMessage.MessageId,
                        text: fullText,
                        parseMode: global::Telegram.Bot.Types.Enums.ParseMode.Html,
                        cancellationToken: cancellationToken);

                    lastEdit = DateTime.UtcNow;
                }
            }

            await bot.EditMessageText(
                chatId: chatId,
                messageId: sentMessage.MessageId,
                text: fullText,
                parseMode: global::Telegram.Bot.Types.Enums.ParseMode.Html,
                cancellationToken: cancellationToken);
        }

        private Task HandleErrorAsync(
            ITelegramBotClient bot,
            Exception exception,
            CancellationToken cancellationToken)
        {
            Console.WriteLine(exception);
            return Task.CompletedTask;
        }
    }
}
