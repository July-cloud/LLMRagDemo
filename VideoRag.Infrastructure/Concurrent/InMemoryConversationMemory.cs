using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using VideoRag.Application.Interfaces;
using VideoRag.Application.Conversation;

namespace VideoRag.Infrastructure.Concurrent
{
    public class InMemoryConversationMemory : IConversationMemory
    {
        private readonly ConcurrentDictionary<string, List<ConversationMessage>> _storage = new();
        private const int MaxMessagesPerConversation = 20;
        public void Add(string conversationId, ConversationMessage message)
        {
            var messages = _storage.GetOrAdd(conversationId, _ => new List<ConversationMessage>());
            messages.Add(message);
            if(messages.Count  > MaxMessagesPerConversation)
            {
                messages.RemoveAt(0);
            }
        }

        public void Clear(string conversationId)
        {
            _storage.TryRemove(conversationId, out _);
        }

        public IReadOnlyList<ConversationMessage> Get(string conversationId)
        {
            if(_storage.TryGetValue(conversationId, out var messages))
                return messages;
            return Array.Empty<ConversationMessage>();
        }
    }
}
