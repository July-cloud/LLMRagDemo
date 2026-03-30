using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Application.Conversation;

namespace VideoRag.Application.Interfaces
{
    public interface IConversationMemory
    {
        IReadOnlyList<ConversationMessage> Get(string conversationId);
        void Add(string  conversationId, ConversationMessage message);
        void Clear(string conversationId);
    }
}
